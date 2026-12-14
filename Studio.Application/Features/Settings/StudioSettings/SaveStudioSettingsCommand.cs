using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.TenantFeatures;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Settings.StudioSettings;

/// <summary>
/// Settings.aspx save. <paramref name="Version"/> is the value returned by the last read; when another admin saved in
/// between, the save is refused with Conflict instead of silently overwriting their change.
/// </summary>
public record SaveStudioSettingsCommand(StudioSettingsDto Settings, string Version) : IRequest<Result<StudioSettingsEnvelope>>;

public class SaveStudioSettingsCommandValidator : AbstractValidator<SaveStudioSettingsCommand>
{
    public SaveStudioSettingsCommandValidator()
    {
        RuleFor(x => x.Settings).NotNull().WithMessage("تنظیمات ارسال نشده است");
        RuleFor(x => x.Version).NotEmpty().WithMessage("نسخه تنظیمات مشخص نیست؛ صفحه را مجدداً بارگذاری کنید");

        When(x => x.Settings != null, () =>
        {
            RuleFor(x => x.Settings.Financial).NotNull().WithMessage("تنظیمات مالی ارسال نشده است");
            RuleFor(x => x.Settings.Appointment).NotNull().WithMessage("تنظیمات نوبت‌دهی ارسال نشده است");
            RuleFor(x => x.Settings.CustomerRegistration).NotNull().WithMessage("تنظیمات ثبت مشتری ارسال نشده است");

            When(x => x.Settings.Financial != null, () =>
            {
                RuleFor(x => x.Settings.Financial.DepositWhenNoDebtAmount)
                    .InclusiveBetween(0, 1_000_000_000_000)
                    .When(x => x.Settings.Financial.DepositWhenNoDebtAmount.HasValue)
                    .WithMessage("مبلغ بیعانه باید یک عدد صحیح و نامنفی باشد");
                RuleFor(x => x.Settings.Financial.InvoiceTaxRatePercent)
                    .Must(p => p >= 0 && p <= 100 && p == decimal.Truncate(p))
                    .WithMessage("درصد مالیات باید عدد صحیحی بین ۰ تا ۱۰۰ باشد");
                RuleFor(x => x.Settings.Financial.DefaultPaymentTab)
                    .Must(t => t == StudioSettingsStore.PaymentTabOnline || t == StudioSettingsStore.PaymentTabInPerson)
                    .WithMessage("تب پیش‌فرض پرداخت معتبر نیست");
                RuleFor(x => x.Settings.Financial.DepositPaymentDefaults)
                    .Must(IsValidProfile)
                    .WithMessage("پیش‌فرض پرداخت بیعانه معتبر نیست");
                RuleFor(x => x.Settings.Financial.DebtPaymentDefaults)
                    .Must(IsValidProfile)
                    .WithMessage("پیش‌فرض پرداخت بدهی معتبر نیست");
                RuleFor(x => x.Settings.Financial.DepositReminderDefaults)
                    .Must(r => r == null
                               || r.CancelHoursBefore >= 1 && r.ReminderHoursBefore <= DepositReminderDefaultsDto.MaxHours
                               && r.ReminderHoursBefore > r.CancelHoursBefore)
                    .WithMessage($"ساعت یادآوری و لغو باید بین ۱ تا {DepositReminderDefaultsDto.MaxHours} باشد و یادآوری پیش از لغو انجام شود");
            });

            When(x => x.Settings.Appointment != null, () =>
            {
                RuleFor(x => x.Settings.Appointment.DefaultDurationMinutes)
                    .Must(m => StudioSettingsStore.AllowedDurations.Contains(m))
                    .WithMessage("مدت زمان پیش‌فرض باید یکی از گزینه‌های مجاز باشد");
                RuleFor(x => x.Settings.Appointment.DefaultBookingMethodId)
                    .Must(id => id is null or > 0)
                    .WithMessage("طریقه نوبت‌گیری پیش‌فرض معتبر نیست");
            });

            RuleFor(x => x.Settings.ProjectRegistration.TeamRoleOrder)
                .Must(o => o.Count <= 20 && o.All(id => id > 0) && o.Distinct().Count() == o.Count)
                .When(x => x.Settings.ProjectRegistration?.TeamRoleOrder != null)
                .WithMessage("ترتیب نقش‌های تیم اجرایی معتبر نیست");

            RuleFor(x => x.Settings.ProjectRegistration.ExecutionTeamOrder)
                .Must(Execution.ExecutionOrder.IsValid)
                .When(x => x.Settings.ProjectRegistration?.ExecutionTeamOrder != null)
                .WithMessage("ترتیب نقش‌های اجرایی معتبر نیست");

            When(x => x.Settings.CustomerRegistration != null, () =>
            {
                RuleFor(x => x.Settings.CustomerRegistration.SectionOrder)
                    .Must(o => o != null
                               && o.Count == StudioSettingsStore.SectionNames.Length
                               && o.Distinct().Count() == o.Count
                               && o.All(StudioSettingsStore.SectionNames.Contains))
                    .WithMessage("ترتیب فرم‌های ثبت مشتری معتبر نیست");
            });
        });
    }

    private static bool IsValidProfile(PaymentDefaultsDto p)
        => p == null
           || p.DefaultPaymentTab is StudioSettingsStore.PaymentTabOnline or StudioSettingsStore.PaymentTabInPerson
           && p.PayTypeId is null or > 0
           && p.CashBankId is null or > 0;
}

public class SaveStudioSettingsCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<SaveStudioSettingsCommand, Result<StudioSettingsEnvelope>>
{
    internal const string ConflictMessage = "تنظیمات در این فاصله توسط کاربر دیگری تغییر کرده است. صفحه را مجدداً بارگذاری کنید.";

    public async Task<Result<StudioSettingsEnvelope>> Handle(SaveStudioSettingsCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;

        // Version check and write under one lock, so two concurrent saves cannot both pass the check.
        var conflict = false;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"studio-settings:{tenantId}", tct);
            var current = await StudioSettingsStore.LoadRawAsync(uow, tenantId, tct);
            if (StudioSettingsStore.Version(current) != request.Version)
            {
                conflict = true;
                return Result.Ok();
            }
            if (!await StudioSettingsStore.NewItemsAreValidAsync(uow, tenantId, current, request.Settings, tct))
                return Result.Invalid("طریقه پرداخت، صندوق / بانک یا طریقه نوبت‌گیری انتخاب‌شده معتبر یا فعال نیست؛ صفحه را مجدداً بارگذاری کنید");
            var features = await TenantFeatureStore.EnabledKeysAsync(uow, tct);
            if (!KeepUnavailableSwitches(features, current, request.Settings))
                return Result.Forbidden(TenantFeatureStore.UnavailableMessage);
            await StudioSettingsStore.ApplyAsync(uow, tenantId, request.Settings, tct);
            return await uow.SaveChangesAsync(tct);
        }, ct);

        if (!saved.Success)
            return saved.Failed<StudioSettingsEnvelope>();
        if (conflict)
            return Result<StudioSettingsEnvelope>.Conflict(ConflictMessage);

        var raw = await StudioSettingsStore.LoadRawAsync(uow, tenantId, ct);
        var result = Result<StudioSettingsEnvelope>.Ok(new StudioSettingsEnvelope
        {
            Settings = StudioSettingsStore.Map(raw),
            Version = StudioSettingsStore.Version(raw),
            BookingMethods = await StudioSettingsStore.BookingMethodsAsync(uow, tenantId, ct),
            ExecutionTeamOrderItems = await Execution.ExecutionOrder.ItemsAsync(uow, ct),
            Features = await TenantFeatureStore.EnabledKeysAsync(uow, ct)
        });
        result.Message = "تنظیمات ذخیره شد";
        return result;
    }

    /// <summary>
    /// The switch of a module the tenant does not have is left as stored (the page sends it back unchanged).
    /// False when the save tries to switch such a module on.
    /// </summary>
    internal static bool KeepUnavailableSwitches(IReadOnlyCollection<string> features,
        IReadOnlyDictionary<string, string> stored, StudioSettingsDto settings)
    {
        var current = StudioSettingsStore.Map(stored);
        if (!features.Contains(TenantFeatureKeys.Survey))
        {
            if (settings.SurveyEnabled == true && current.SurveyEnabled != true)
                return false;
            settings.SurveyEnabled = null;
        }
        if (!features.Contains(TenantFeatureKeys.Loyalty))
        {
            if (settings.LoyaltyClubEnabled == true && current.LoyaltyClubEnabled != true)
                return false;
            settings.LoyaltyClubEnabled = null;
        }
        return true;
    }
}

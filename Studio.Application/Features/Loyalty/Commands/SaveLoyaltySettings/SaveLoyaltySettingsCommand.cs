using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Loyalty.Queries.GetLoyaltySettings;
using Studio.Domain.Entities.Loyalty;

namespace Studio.Application.Features.Loyalty.Commands.SaveLoyaltySettings;

/// <summary>LoyaltySettings.aspx save. Last write wins (single admin screen). The on/off switch is on Settings.aspx.</summary>
public class SaveLoyaltySettingsCommand : IRequest<Result<LoyaltySettingsDto>>
{
    public LoyaltySettingsDto Settings { get; set; }
}

public class SaveLoyaltySettingsCommandValidator : AbstractValidator<SaveLoyaltySettingsCommand>
{
    private static readonly string[] SmsVariables = ["{name}", "{balance}", "{code}", "{date}"];
    public const int MaxSmsLength = 500;

    public SaveLoyaltySettingsCommandValidator()
    {
        RuleFor(x => x.Settings).NotNull().WithMessage("تنظیمات ارسال نشده است");
        When(x => x.Settings != null, () =>
        {
            RuleFor(x => x.Settings.DefaultExpiry).InclusiveBetween(1, 3650).WithMessage("مدت اعتبار باید بین ۱ تا ۳۶۵۰ روز باشد");
            RuleFor(x => x.Settings.MinAmount).InclusiveBetween(0, 1_000_000_000_000m).WithMessage("حداقل مبلغ معتبر نیست");
            RuleFor(x => x.Settings.PointRatio).InclusiveBetween(1, 1_000_000_000_000m).WithMessage("نسبت امتیاز باید حداقل ۱ باشد");
            RuleFor(x => x.Settings.PointValue).InclusiveBetween(0, 1_000_000_000_000m).WithMessage("ارزش هر امتیاز معتبر نیست");
            RuleFor(x => x.Settings.SmsAward).NotEmpty().MaximumLength(MaxSmsLength).Must(OnlyKnownVariables).WithMessage("قالب پیامک صدور جایزه معتبر نیست");
            RuleFor(x => x.Settings.SmsExpire).NotEmpty().MaximumLength(MaxSmsLength).Must(OnlyKnownVariables).WithMessage("قالب پیامک انقضا معتبر نیست");
            RuleFor(x => x.Settings.SmsWelcome).NotEmpty().MaximumLength(MaxSmsLength).Must(OnlyKnownVariables).WithMessage("قالب پیام خوشامدگویی معتبر نیست");
        });
    }

    /// <summary>Only {name} {balance} {code} {date} may appear in braces, so a typo never reaches a customer.</summary>
    private static bool OnlyKnownVariables(string template)
    {
        if (template == null) return true;
        var rest = template;
        foreach (var v in SmsVariables) rest = rest.Replace(v, string.Empty);
        return !rest.Contains('{') && !rest.Contains('}');
    }
}

public class SaveLoyaltySettingsCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<SaveLoyaltySettingsCommand, Result<LoyaltySettingsDto>>
{
    public async Task<Result<LoyaltySettingsDto>> Handle(SaveLoyaltySettingsCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        if (!await LoyaltyRules.IsEnabledAsync(uow, tenantId, ct))
            return Result<LoyaltySettingsDto>.Forbidden(LoyaltyRules.DisabledMessage);

        var s = request.Settings;
        // The unique TenantId index settles two admins creating the first row at once.
        var row = await uow.LoyaltySettings.FirstOrDefaultAsync(ct);
        if (row == null)
        {
            row = new LoyaltySettings();
            uow.LoyaltySettings.Add(row);
        }

        row.CreditEnabled = s.Credit;
        row.CouponEnabled = s.Coupon;
        row.PointsEnabled = s.Points;
        row.Stacking = s.Stacking;
        row.OnlySettled = s.OnlySettled;
        row.SmsEnabled = s.SmsEnabled;
        row.DefaultExpiryDays = s.DefaultExpiry;
        row.MinAmount = s.MinAmount;
        row.PointRatio = s.PointRatio;
        row.PointValue = s.PointValue;
        row.SmsAward = s.SmsAward.Trim();
        row.SmsExpire = s.SmsExpire.Trim();
        row.SmsWelcome = s.SmsWelcome.Trim();

        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return saved.Failed<LoyaltySettingsDto>();

        var result = Result<LoyaltySettingsDto>.Ok(GetLoyaltySettingsQueryHandler.Map(row));
        result.Message = "تنظیمات باشگاه ذخیره شد";
        return result;
    }
}

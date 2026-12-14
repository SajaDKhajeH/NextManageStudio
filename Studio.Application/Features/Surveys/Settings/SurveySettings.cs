using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Surveys.Common;
using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Settings;

public class SurveySettingsDto
{
    public bool Enabled { get; set; }
    public SurveyDeliveryPolicy DeliveryPolicy { get; set; }
    public int LowThreshold { get; set; }
    public bool AutoFollowup { get; set; }
    [System.Text.Json.Serialization.JsonNumberHandling(System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString)]
    public long? TrackingTypeId { get; set; }
    public long? FollowupAssigneeUserId { get; set; }
    public int FollowupWithinHours { get; set; }
    public bool Reminder { get; set; }
    public int ReminderHours { get; set; }
    public int ExpiryDays { get; set; }
    public bool ConsentRequired { get; set; }
    public string SmsInitialText { get; set; }
    public string SmsReminderText { get; set; }

    public const string DefaultInitialText = "مشتری عزیز، از همراهی شما سپاسگزاریم. لطفاً نظر خود را ثبت کنید: {SurveyLink}";
    public const string DefaultReminderText = "مشتری گرامی، لطفاً نظرسنجی آتلیه را تکمیل نمایید: {SurveyLink}";

    public static SurveySettingsDto Defaults() => From(new SurveySetting
    {
        SmsInitialText = DefaultInitialText,
        SmsReminderText = DefaultReminderText
    });

    public static SurveySettingsDto From(SurveySetting s) => new()
    {
        Enabled = s.Enabled,
        DeliveryPolicy = s.DeliveryPolicy,
        LowThreshold = s.LowThreshold,
        AutoFollowup = s.AutoFollowup,
        TrackingTypeId = s.TrackingTypeId,
        FollowupAssigneeUserId = s.FollowupAssigneeUserId,
        FollowupWithinHours = s.FollowupWithinHours,
        Reminder = s.Reminder,
        ReminderHours = s.ReminderHours,
        ExpiryDays = s.ExpiryDays,
        ConsentRequired = s.ConsentRequired,
        SmsInitialText = s.SmsInitialText,
        SmsReminderText = s.SmsReminderText
    };
}

public record GetSurveySettingsQuery : IRequest<SurveySettingsDto>;

public class GetSurveySettingsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetSurveySettingsQuery, SurveySettingsDto>
{
    public async Task<SurveySettingsDto> Handle(GetSurveySettingsQuery request, CancellationToken ct)
    {
        var row = await uow.SurveySettings.AsNoTracking().FirstOrDefaultAsync(ct);
        return row is null ? SurveySettingsDto.Defaults() : SurveySettingsDto.From(row);
    }
}

public class SaveSurveySettingsCommand : SurveySettingsDto, IRequest<Result>;

public class SaveSurveySettingsCommandValidator : AbstractValidator<SaveSurveySettingsCommand>
{
    public SaveSurveySettingsCommandValidator()
    {
        RuleFor(x => x.DeliveryPolicy).IsInEnum();
        RuleFor(x => x.LowThreshold).InclusiveBetween(1, 3).WithMessage("آستانه نارضایتی باید بین ۱ تا ۳ باشد");
        RuleFor(x => x.ExpiryDays).InclusiveBetween(1, 90).WithMessage("مدت اعتبار لینک باید بین ۱ تا ۹۰ روز باشد");
        RuleFor(x => x.ReminderHours).InclusiveBetween(1, 720).WithMessage("فاصله یادآوری باید بین ۱ تا ۷۲۰ ساعت باشد");
        RuleFor(x => x.FollowupWithinHours).InclusiveBetween(1, 168).WithMessage("مهلت رسیدگی باید بین ۱ تا ۱۶۸ ساعت باشد");
        RuleFor(x => x.SmsInitialText).NotEmpty().MaximumLength(500)
            .Must(t => t != null && t.Contains("{SurveyLink}")).WithMessage("متن پیامک اولیه باید شامل {SurveyLink} باشد");
        RuleFor(x => x.SmsReminderText).NotEmpty().MaximumLength(500)
            .Must(t => t != null && t.Contains("{SurveyLink}")).WithMessage("متن پیامک یادآوری باید شامل {SurveyLink} باشد");
    }
}

public class SaveSurveySettingsCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<SaveSurveySettingsCommand, Result>
{
    // Same lock as Setting/StudioSettings: the shared switch changes atomically with that page's version check, and a
    // stale general-settings form (its version covers the switch) gets a conflict instead of silently reverting it.
    public Task<Result> Handle(SaveSurveySettingsCommand request, CancellationToken ct)
        => uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"studio-settings:{tenantService.CurrentTenant.TenantId}", tct);
            return await SaveAsync(request, tct);
        }, ct);

    private async Task<Result> SaveAsync(SaveSurveySettingsCommand request, CancellationToken ct)
    {
        if (request.FollowupAssigneeUserId is long userId
            && !await uow.Users.AnyAsync(u => u.Id == userId, ct))
        {
            return Result.NotFound("کاربر انتخاب‌شده برای رسیدگی یافت نشد");
        }

        if (request.TrackingTypeId is long typeId
            && !await uow.Items.AnyAsync(i => i.Id == typeId && i.Active && i.CategoryId == (short)Categories.TrackType, ct))
        {
            return Result.NotFound("نوع پیگیری انتخاب‌شده یافت نشد");
        }

        if (request.Enabled && !await TenantFeatureStore.IsEnabledAsync(uow, Studio.Shared.Constants.TenantFeatureKeys.Survey, ct))
            return Result.Forbidden(TenantFeatureStore.UnavailableMessage);

        var row = await SurveyEnabledStore.GetOrCreateRowAsync(uow, ct);

        // The one shared switch: going off cancels unsent invitations, going on starts the no-backlog window.
        await SurveyEnabledStore.SetEnabledAsync(uow, request.Enabled, ct);
        row.DeliveryPolicy = request.DeliveryPolicy;
        row.LowThreshold = request.LowThreshold;
        row.AutoFollowup = request.AutoFollowup;
        row.TrackingTypeId = request.TrackingTypeId;
        row.FollowupAssigneeUserId = request.FollowupAssigneeUserId;
        row.FollowupWithinHours = request.FollowupWithinHours;
        row.Reminder = request.Reminder;
        row.ReminderHours = request.ReminderHours;
        row.ExpiryDays = request.ExpiryDays;
        row.ConsentRequired = request.ConsentRequired;
        row.SmsInitialText = request.SmsInitialText.Trim();
        row.SmsReminderText = request.SmsReminderText.Trim();

        return await uow.SaveChangesAsync(ct);
    }
}

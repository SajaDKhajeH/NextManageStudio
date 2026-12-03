using FluentValidation;

namespace Studio.Application.Features.NotificationSchedules.Queries.GetNotificationSchedulePreview;

/// <summary>Read-only preview of who a queued SMS would reach, and when, if it were delivered now.</summary>
public record GetNotificationSchedulePreviewQuery(long Id) : IRequest<Result<NotificationSchedulePreviewDto>>;

public class GetNotificationSchedulePreviewQueryValidator : AbstractValidator<GetNotificationSchedulePreviewQuery>
{
    public GetNotificationSchedulePreviewQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("شناسه پیامک معتبر نیست");
    }
}

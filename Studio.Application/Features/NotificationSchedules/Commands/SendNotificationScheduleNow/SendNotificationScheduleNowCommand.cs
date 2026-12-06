using FluentValidation;

namespace Studio.Application.Features.NotificationSchedules.Commands.SendNotificationScheduleNow;

/// <summary>Moves a pending queued SMS to "now"; the SMS worker sends it on its next run (within the sending window).</summary>
public record SendNotificationScheduleNowCommand(long Id) : IRequest<Result>;

public class SendNotificationScheduleNowCommandValidator : AbstractValidator<SendNotificationScheduleNowCommand>
{
    public SendNotificationScheduleNowCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("شناسه پیامک معتبر نیست");
    }
}

namespace Studio.Application.Features.NotificationSchedules.Commands.DeleteNotificationSchedule;

public record DeleteNotificationScheduleCommand(long Id) : IRequest<Result>;
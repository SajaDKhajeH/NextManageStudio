namespace Studio.Application.Features.Notification.Commands.DeleteNotification;

/// <summary>Soft-deletes one SMS history row (<c>Notification</c>), never a queue row (<c>NotificationSchedule</c>).</summary>
public sealed record DeleteNotificationCommand(long Id) : IRequest<Result>;

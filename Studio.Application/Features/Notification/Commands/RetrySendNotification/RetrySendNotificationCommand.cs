namespace Studio.Application.Features.Notification.Commands.RetrySendNotification;

public sealed record RetrySendNotificationCommand(
long[] Ids
) : IRequest<Result<List<Result>>>;

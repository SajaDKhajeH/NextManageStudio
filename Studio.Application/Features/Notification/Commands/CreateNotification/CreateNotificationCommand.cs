using Studio.Domain.Enums;

namespace Studio.Application.Features.Notification.Commands.CreateNotification;

public sealed record CreateNotificationCommand(
long[] FamilyIds,
bool SendToFather,
bool SendToMother,
string Text
) : IRequest<Result>;

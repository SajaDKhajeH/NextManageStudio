namespace Studio.Application.Features.Families.Queries.GetFamilyNotification;

public record GetFamilyNotificationQuery(
    long Id,
    string NotificationKey,
    long? ScheduleId = null
    ) : IRequest<Result<GetFamilyNotificationDto>>;

namespace Studio.Application.Features.Families.Queries.GetFamilyNotification;

public record GetFamilyNotificationQuery(long Id) : IRequest<Result<GetFamilyNotificationDto>>;

namespace Studio.Application.Features.Families.Queries.GetFamilyNotification;

public record GetFamilyNotificationQuery(Guid Id) : IRequest<Result<GetFamilyNotificationDto>>;

namespace Studio.Application.Features.Families.Queries.GetFamilyInfoForTrackingModal;

public record GetFamilyInfoForTrackingModalQuery(string familyId) : IRequest<Result<FamilyInfoForTrackingDto>>;

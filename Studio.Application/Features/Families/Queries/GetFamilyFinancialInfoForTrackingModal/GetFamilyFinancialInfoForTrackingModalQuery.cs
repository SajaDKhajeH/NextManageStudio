namespace Studio.Application.Features.Families.Queries.GetFamilyFinancialInfoForTrackingModal;

public record GetFamilyFinancialInfoForTrackingModalQuery(string familyId) : IRequest<Result<FamilyFinancialInfoForTrackingDto>>;

namespace Studio.Application.Features.Tags.Tags.Queries.GetTagsByFamily;

public record GetTagsByFamilyQuery(long FamilyId) : IRequest<List<FamilyTagDto>>;

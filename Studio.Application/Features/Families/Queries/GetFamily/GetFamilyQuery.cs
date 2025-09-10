namespace Studio.Application.Features.Families.Queries.GetFamily;

public record GetFamilyQuery(long Id) : IRequest<Result<GetFamilyDto>>;

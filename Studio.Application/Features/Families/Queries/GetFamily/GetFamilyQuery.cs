namespace Studio.Application.Features.Families.Queries.GetFamily;

public record GetFamilyQuery(Guid Id) : IRequest<Result<GetFamilyDto>>;

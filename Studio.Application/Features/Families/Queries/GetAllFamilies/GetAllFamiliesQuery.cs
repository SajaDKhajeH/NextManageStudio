using Studio.Application.Dtos;

namespace Studio.Application.Features.Families.Queries.GetAllFamilies;

public record GetAllFamiliesQuery
    (
        string Search = "",
        long? FilterFamilyId = null
    ) : IRequest<List<GetAllFamiliesDto>>;

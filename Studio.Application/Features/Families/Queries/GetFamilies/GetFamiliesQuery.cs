using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Families.Queries.GetFamilies
{
    public class GetFamiliesQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<FamilyDto>>;
}

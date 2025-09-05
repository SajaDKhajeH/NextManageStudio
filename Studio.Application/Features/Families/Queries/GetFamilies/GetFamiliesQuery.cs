using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Families.Queries.GetFamilies;

public class GetFamiliesQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<FamilyDto>>
{
    public string FromDate { get; set; }
    public string ToDate { get; set; }
    public bool Active { get; set; }
    public long? Creator { get; set; }
    public long? HospitalId { get; set; }
    public long? DiscoveryMethod { get; set; }
}

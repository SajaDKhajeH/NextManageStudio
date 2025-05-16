using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Families.Queries.GetFamilies
{
    public class GetFamiliesQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<FamilyDto>>
    {
        public string FromDate { get; set; }
        public string ToDate { get; set; }
        public bool Active { get; set; }
        public Guid? Creator { get; set; }
        public Guid? HospitalId { get; set; }
        public Guid? DiscoveryMethod { get; set; }
    }
}

using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Costs.Queries.GetCosts;

public class GetCostsQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<CostDto>>
{
    public long? CreatorId { get; set; }
    public long? PayFromId { get; set; }
    public long? PayToId { get; set; }
    public long? ExpenseTypeId { get; set; }
    public long? PayTypeId { get; set; }
    public string FromDate { get; set; }
    public string ToDate { get; set; }
    public long? ProjectId { get; set; }
}
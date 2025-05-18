using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Costs.Queries.GetCosts;

public class GetCostsQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<CostDto>>
{
    public Guid? CreatorId { get; set; }
    public Guid? PayFromId { get; set; }
    public Guid? PayToId { get; set; }
    public Guid? ExpenseTypeId { get; set; }
    public Guid? PayTypeId { get; set; }
}
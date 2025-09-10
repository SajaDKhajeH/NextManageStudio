namespace Studio.Application.Features.Costs.Queries.GetCost
{
    public record GetCostQuery(long CostId) : IRequest<Result<GetCostDto>>;
}
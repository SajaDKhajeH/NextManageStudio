namespace Studio.Application.Features.Costs.Queries.GetCost
{
    public record GetCostQuery(Guid CostId) : IRequest<Result<GetCostDto>>;
}
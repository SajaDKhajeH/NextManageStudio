using Studio.Application.Features.Costs.Queries.GetCost;

namespace Studio.Application.Features.Costs.Queries;

public class GetCostQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetCostQuery, Result<GetCostDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result<GetCostDto>> Handle(GetCostQuery request, CancellationToken cancellationToken)
    {
        var cost = await _uow.Costs
            .Where(x => x.Id == request.CostId)
            .Select(x => new GetCostDto
            {
                Date = x.Date,
                Desc = x.Description,
                ExpenseTypeId = x.ExpenseTypeId,
                PayTypeId = x.PayTypeId,
                PayFromId = x.PayFromId,
                PayToId = x.PayToId,
                Price = x.Price,
                TrackingCode = x.TrackingCode
            }).FirstOrDefaultAsync(cancellationToken);

        if (cost == null)
        {
            return Result<GetCostDto>.Failed("Cost with ID {request.CostId} not found.");
        }

        return Result<GetCostDto>.Ok(cost);
    }
}
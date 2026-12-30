using Studio.Application.Features.Costs.Queries.GetCost;

namespace Studio.Application.Features.Costs.Queries;

public class GetCostQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetCostQuery, Result<GetCostDto>>
{
    public async Task<Result<GetCostDto>> Handle(GetCostQuery request, CancellationToken cancellationToken)
    {
        var cost = await uow.Costs
            .Where(x => x.Id == request.CostId)
            .Select(x => new GetCostDto
            {
                Date = x.Date,
                Desc = x.Description,
                ExpenseTypeId = x.ExpenseTypeId,
                PayTypeId = x.PayTypeId,
                PayFromId = x.PayFromId,
                PayFrom = $"{x.PayFrom.FirstName} {x.PayFrom.LastName}",
                ExpenseTitle = x.ExpenseType.Title,
                PayToId = x.PayToId,
                Price = x.Price,
                TrackingCode = x.TrackingCode,
                ProjectId = x.ProjectId
            }).FirstOrDefaultAsync(cancellationToken);

        if (cost == null)
        {
            return Result<GetCostDto>.Failed("Cost with ID {request.CostId} not found.");
        }

        if (cost.ProjectId != null)
            cost.Project = (await CostProjects.TitlesAsync(uow, [cost.ProjectId.Value], cancellationToken)).GetValueOrDefault(cost.ProjectId.Value);

        return Result<GetCostDto>.Ok(cost);
    }
}
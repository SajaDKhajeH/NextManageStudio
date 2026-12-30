using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Costs.Commands.UpdateCost;

public class UpdateCostCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateCostCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateCostCommand request, CancellationToken cancellationToken)
    {
        var cost = await uow.Costs.FindAsync(request.Id, cancellationToken);

        if (cost == null)
        {
            return Result<long>.Failed("Cost entity not found.");
        }

        // An expense keeps the project it already had, whatever became of that project.
        if (request.ProjectId != cost.ProjectId && !await CostProjects.ExistsAsync(uow, request.ProjectId, cancellationToken))
            return Result<long>.Invalid(CostProjects.NotFoundMessage);

        cost.ExpenseTypeId = request.ExpenseTypeId;
        cost.Price = request.Price;
        cost.Date = new PersianDate(request.Date).Date;
        cost.PayTypeId = request.PayTypeId;
        cost.TrackingCode = request.TrackingCode;
        cost.PayFromId = request.PayFromId;
        cost.PayToId = request.PayToId;
        cost.Description = request.Desc;
        cost.ProjectId = request.ProjectId;

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return result.Failed<long>();
        }

        return Result<long>.Ok(cost.Id);
    }
}
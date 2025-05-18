using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Costs.Commands.UpdateCost;
public class UpdateCostCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateCostCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(UpdateCostCommand request, CancellationToken cancellationToken)
    {
        var cost = await uow.Costs.FindAsync(request.Id, cancellationToken);

        if (cost == null)
        {
            return Result<Guid>.Failed("Cost entity not found.");
        }

        cost.ExpenseTypeId = request.ExpenseTypeId;
        cost.Price = request.Price;
        cost.Date = new PersianDate(request.Date).Date;
        cost.PayTypeId = request.PayTypeId;
        cost.TrackingCode = request.TrackingCode;
        cost.PayFromId = request.PayFromId;
        cost.PayToId = request.PayToId;
        cost.Description = request.Desc;

        uow.Costs.Update(cost);

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return result.Failed<Guid>();
        }

        return Result<Guid>.Ok(cost.Id);
    }
}
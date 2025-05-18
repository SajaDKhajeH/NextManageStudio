using Studio.Domain.Entities;

namespace Studio.Application.Features.Costs.Commands.CreateCost;
public class CreateCostCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateCostCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateCostCommand request, CancellationToken cancellationToken)
    {
        var cost = new Cost
        {
            ExpenseTypeId = request.CostTypeId,
            Price = request.Price,
            Date = request.Date,
            PayTypeId = request.PaidType,
            TrackingCode = request.RefNumber,
            PayFromId = request.PaidFrom,
            PayToId = request.PaidTo,
            Description = request.Desc
        };

        uow.Costs.Add(cost);
        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return result.Failed<Guid>();
        }

        return Result<Guid>.Ok(cost.Id);
    }
}
using Studio.Domain.Entities;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Costs.Commands.CreateCost;
public class CreateCostCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateCostCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateCostCommand request, CancellationToken cancellationToken)
    {
        var cost = new Cost
        {
            ExpenseTypeId = request.ExpenseTypeId,
            Price = request.Price,
            Date = new PersianDate(request.Date).Date,
            PayTypeId = request.PayTypeId,
            TrackingCode = request.TrackingCode,
            PayFromId = request.PayFromId,
            PayToId = request.PayToId,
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
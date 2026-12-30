using Studio.Domain.Entities;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Costs.Commands.CreateCost;

public class CreateCostCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateCostCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateCostCommand request, CancellationToken ct)
    {
        if (!await CostProjects.ExistsAsync(uow, request.ProjectId, ct))
            return Result<long>.Invalid(CostProjects.NotFoundMessage);

        var cost = new Cost
        {
            ExpenseTypeId = request.ExpenseTypeId,
            Price = request.Price,
            Date = new PersianDate(request.Date).Date,
            PayTypeId = request.PayTypeId,
            TrackingCode = request.TrackingCode,
            PayFromId = request.PayFromId,
            PayToId = request.PayToId,
            Description = request.Desc,
            ProjectId = request.ProjectId
        };

        uow.Costs.Add(cost);
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            return result.Failed<long>();
        }

        return Result<long>.Ok(cost.Id);
    }
}
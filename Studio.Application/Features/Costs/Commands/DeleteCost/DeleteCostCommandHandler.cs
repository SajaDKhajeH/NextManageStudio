namespace Studio.Application.Features.Costs.Commands.DeleteCost;

public class DeleteCostCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteCostCommand, Result>
{
    public async Task<Result> Handle(DeleteCostCommand request, CancellationToken cancellationToken)
    {
        var cost = await uow.Costs.FindAsync(request.Id, cancellationToken);

        if (cost == null)
        {
            return Result.Failed("Cost not found.");
        }

        uow.Costs.Remove(cost);

        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}
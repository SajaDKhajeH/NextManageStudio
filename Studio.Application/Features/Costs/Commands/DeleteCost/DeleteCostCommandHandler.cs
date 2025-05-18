namespace Studio.Application.Features.Costs.Commands.DeleteCost;

public class DeleteCostCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteCostCommand, Result>
{
    public async Task<Result> Handle(DeleteCostCommand request, CancellationToken cancellationToken)
    {
        var Cost = await uow.Costs.FindAsync(request.Id, cancellationToken);

        if (Cost == null)
        {
            return Result.Failed("Cost not found.");
        }

        uow.Costs.Remove(Cost);

        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}

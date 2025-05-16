namespace Studio.Application.Features.BasicInfo.Commands.DeleteItem;

public class DeleteItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteItemCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result> Handle(DeleteItemCommand request, CancellationToken cancellationToken)
    {
        var item = await _uow.Items.FindAsync(request.Id, cancellationToken);

        if (item == null)
        {
            return Result.Failed("Item not found.");
        }

        _uow.Items.Remove(item);

        var result = await _uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}

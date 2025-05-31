namespace Studio.Application.Features.BasicInfo.Commands.UpdateItem;

public class UpdateItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateItemCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(UpdateItemCommand request, CancellationToken cancellationToken)
    {
        var item = await uow.Items.SingleOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
        if (item == null)
            return Result<Guid>.Failed("record not found!");

        item.Title = request.Title;
        item.Active = request.Active;
        item.Priority = request.Priority;

        uow.Items.Update(item);

        var res = await uow.SaveChangesAsync(cancellationToken);

        if (!res.Success)
            return res.Failed<Guid>();

        return Result<Guid>.Ok(item.Id);
    }
}

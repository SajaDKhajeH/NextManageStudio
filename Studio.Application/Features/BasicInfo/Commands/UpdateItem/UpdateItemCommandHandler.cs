namespace Studio.Application.Features.BasicInfo.Commands.UpdateItem;

public class UpdateItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateItemCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateItemCommand request, CancellationToken cancellationToken)
    {
        var item = await uow.Items.SingleOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
        if (item == null)
        {
            return Result<long>.Failed("شناسه ارسالی یافت نشد!");
        }

        var duplicateTitle = await uow.Items.Where
                (x =>
                    x.Title == request.Title &&
                    x.CategoryId == request.CategoryId &&
                    x.Id != request.Id
                ).AnyAsync(cancellationToken);
        if (duplicateTitle)
        {
            return Result<long>.Failed("این نام قبلا ثبت شده است");
        }

        if (request.Priority > 0)
        {
            var duplicatePriority = await uow.Items.Where
                (x =>
                    x.Priority == request.Priority &&
                    x.CategoryId == request.CategoryId &&
                    x.Id != request.Id
                ).AnyAsync(cancellationToken);
            if (duplicatePriority)
            {
                return Result<long>.Failed("برای این نوع قبلا این اولویت را ثبت کردید");
            }
        }


        item.Title = request.Title;
        item.Active = request.Active;
        item.Priority = request.Priority;
        item.Color = request.Color;

        uow.Items.Update(item);

        var res = await uow.SaveChangesAsync(cancellationToken);

        if (!res.Success)
            return res.Failed<long>();

        return Result<long>.Ok(item.Id);
    }
}

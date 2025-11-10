namespace Studio.Application.Features.BasicInfo.Commands.UpdateItemDesc;


public class UpdateItemDescCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateItemDescCommand, Result>
{
    public async Task<Result> Handle(UpdateItemDescCommand request, CancellationToken ct)
    {
        var item = await uow.Items.SingleOrDefaultAsync(x => x.Id == request.Id, ct);
        if (item == null)
        {
            return Result.Failed("شناسه ارسالی یافت نشد!");
        }

        item.Desc = request.Desc;

        var res = await uow.SaveChangesAsync(ct);

        return res;
    }
}
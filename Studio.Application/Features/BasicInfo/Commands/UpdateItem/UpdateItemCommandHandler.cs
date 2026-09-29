namespace Studio.Application.Features.BasicInfo.Commands.UpdateItem;

public class UpdateItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateItemCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateItemCommand request, CancellationToken ct)
    {
        var item = await uow.Items.SingleOrDefaultAsync(x => x.Id == request.Id, ct);
        if (item == null)
        {
            return Result<long>.Failed("شناسه ارسالی یافت نشد!");
        }

        var duplicateTitle = await uow.Items.Where
                (x =>
                    x.Title == request.Title &&
                    x.CategoryId == request.CategoryId &&
                    x.ParentId == request.ParentId &&
                    x.Id != request.Id
                ).AnyAsync(ct);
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
                    x.ParentId == request.ParentId &&
                    x.Id != request.Id
                ).AnyAsync(ct);
            if (duplicatePriority)
            {
                return Result<long>.Failed("برای این نوع قبلا این اولویت را ثبت کردید");
            }
        }

        if (request.CustomerAgreement)
        {
            var duplicateCustomerAgreement = await uow.Items.Where
                    (x =>
                        x.CustomerAgreement &&
                        x.CategoryId == request.CategoryId &&
                        x.Id != request.Id
                    ).AnyAsync(ct);
            if (duplicateCustomerAgreement)
            {
                return Result<long>.Failed("'تأیید مشتری' را فقط برای یک مرحله می توانید فعال کنید");
            }
        }


        item.Title = request.Title;
        item.Active = request.Active;
        item.Priority = request.Priority;
        item.Color = request.Color;
        item.CustomerAgreement = request.CustomerAgreement;
        item.ParentId = request.ParentId;
        item.DefaultProjectTypeId = request.DefaultProjectTypeId;

        uow.Items.Update(item);

        var res = await uow.SaveChangesAsync(ct);

        if (!res.Success)
            return res.Failed<long>();

        return Result<long>.Ok(item.Id);
    }
}

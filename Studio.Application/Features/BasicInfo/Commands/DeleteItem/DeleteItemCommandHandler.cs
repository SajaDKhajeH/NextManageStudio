using Studio.Domain.Entities;

namespace Studio.Application.Features.BasicInfo.Commands.DeleteItem;

public class DeleteItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteItemCommand, Result>
{
    public async Task<Result> Handle(DeleteItemCommand request, CancellationToken ct)
    {
        var item = await uow.Items
            .Where(x => x.Id == request.Id)
            .Include(x => x.Category)
            .SingleOrDefaultAsync(ct);
        if (item == null)
        {
            return Result.Failed("شناسه ارسالی یافت نشد!");
        }

        //if (item.Category.IsSystemic)
        //{
        //    return Result.Failed("این مورد سیستمی هست و اجازه حذف ندارید!");
        //}

        var canDelete = await CheckCanDeleteAsync(item, ct);
        if (!canDelete.Success)
            return canDelete;

        uow.Items.Remove(item);

        var result = await uow.SaveChangesAsync(ct);
        return result;
    }

    private async Task<Result> CheckCanDeleteAsync(Item item, CancellationToken ct)
    {
        if (item.CategoryId == ((short)Domain.Enums.Categories.ExpenseType))
        {
            var hasCost = await uow.Costs.AnyAsync(x => x.ExpenseTypeId == item.Id, ct);
            if (hasCost)
            {
                return Result.Failed("برای این نوع هزینه اطلاعات ثبت شده است امکان حذف وجود ندارد!");
            }
        }
        else if (item.CategoryId == ((short)Domain.Enums.Categories.PayType))
        {
            var hasCost = await uow.Costs.AnyAsync(x => x.PayTypeId == item.Id, ct);
            if (hasCost)
            {
                return Result.Failed("برای این طریقه پرداخت در هزینه ها اطلاعات ثبت شده است امکان حذف وجود ندارد!");
            }
        }
        else if (item.CategoryId == ((short)Domain.Enums.Categories.ScheduleCancelationReason))
        {
            var hasSchedule = await uow.Schedules.AnyAsync(x => x.CancelCauseId == item.Id, ct);
            if (hasSchedule)
            {
                return Result.Failed("این علت لغو نوبت برای نوبت های ثبت شده استفاده شده");
            }
        }
        else if (item.CategoryId == ((short)Domain.Enums.Categories.Hall))
        {
            var hasSchedule = await uow.Schedules.AnyAsync(x => x.HallId != null && x.HallId == item.Id, ct);
            if (hasSchedule)
            {
                return Result.Failed("این سالن برای نوبت های ثبت شده استفاده شده");
            }
        }
        else if (item.CategoryId == ((short)Domain.Enums.Categories.Location))
        {
            var hasSchedule = await uow.Schedules.AnyAsync(x => x.LocationId != null && x.LocationId == item.Id, ct);
            if (hasSchedule)
            {
                return Result.Failed("این لوکیشن برای نوبت های ثبت شده استفاده شده");
            }
        }
        return Result.Ok();
    }
}

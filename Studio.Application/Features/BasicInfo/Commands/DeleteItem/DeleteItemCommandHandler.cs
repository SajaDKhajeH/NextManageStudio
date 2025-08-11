using Studio.Domain.Entities;

namespace Studio.Application.Features.BasicInfo.Commands.DeleteItem;

public class DeleteItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteItemCommand, Result>
{
    public async Task<Result> Handle(DeleteItemCommand request, CancellationToken cancellationToken)
    {
        var item = await uow.Items
            .Where(x => x.Id == request.Id)
            .Include(x => x.Category)
            .SingleOrDefaultAsync(cancellationToken);
        if (item == null)
        {
            return Result.Failed("شناسه ارسالی یافت نشد!");
        }

        //if (item.Category.IsSystemic)
        //{
        //    return Result.Failed("این مورد سیستمی هست و اجازه حذف ندارید!");
        //}

        var canDelete = await CheckCanDeleteAsync(item, cancellationToken);
        if (!canDelete.Success)
            return canDelete;

        uow.Items.Remove(item);

        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }

    private async Task<Result> CheckCanDeleteAsync(Item item, CancellationToken cancellationToken)
    {
        if (item.CategoryId == ((short)Domain.Enums.Categories.ExpenseType))
        {
            var hasCost = await uow.Costs.AnyAsync(x => x.ExpenseTypeId == item.Id, cancellationToken);
            if (hasCost)
            {
                return Result.Failed("برای این نوع هزینه اطلاعات ثبت شده است امکان حذف وجود ندارد!");
            }
        }
        else if (item.CategoryId == ((short)Domain.Enums.Categories.PayType))
        {
            var hasCost = await uow.Costs.AnyAsync(x => x.PayTypeId == item.Id, cancellationToken);
            if (hasCost)
            {
                return Result.Failed("برای این طریقه پرداخت در هزینه ها اطلاعات ثبت شده است امکان حذف وجود ندارد!");
            }
            //TODO:::
            //          IF EXISTS(SELECT 1 FROM dbo.Vi_FactorPaid WHERE FP_PaidType = @Id)

            //              begin
            //                  SET @Message = N'برای این طریقه پرداخت در پرداختی فاکتور اطلاعات ثبت شده است امکان حذف وجود ندارد'

            //                  SET @HasError = 1

            //                  RETURN  0

            //              END
        }
        else if (item.CategoryId == ((short)Domain.Enums.Categories.ScheduleCancelationReason))
        {
            var hasSchedule = await uow.Schedules.AnyAsync(x => x.CancelCauseId == item.Id, cancellationToken);
            if (hasSchedule)
            {
                return Result.Failed("این علت لغو نوبت برای نوبت های ثبت شده استفاده شده");
            }
        }
        return Result.Ok();
    }
}

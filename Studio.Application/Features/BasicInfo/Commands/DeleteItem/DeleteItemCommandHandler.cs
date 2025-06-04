namespace Studio.Application.Features.BasicInfo.Commands.DeleteItem;

public class DeleteItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteItemCommand, Result>
{
    public async Task<Result> Handle(DeleteItemCommand request, CancellationToken cancellationToken)
    {
        var item = await uow.Items.FindAsync(request.Id, cancellationToken);
        if (item == null)
        {
            return Result<Guid>.Failed("شناسه ارسالی یافت نشد!");
        }

        if (item.Category.IsSystemic)
        {
            return Result<Guid>.Failed("این مورد سیستمی هست و اجازه حذف ندارید!");
        }
        
        if(item.CategoryId == ((short)Domain.Enums.Categories.ExpenseType))
        {
            var hasCost = await uow.Costs.AnyAsync(x => x.ExpenseTypeId == item.Id, cancellationToken);
            if(hasCost)
            {
                return Result<Guid>.Failed("برای این نوع هزینه اطلاعات ثبت شده است امکان حذف وجود ندارد!");
            }
        }
        if (item.CategoryId == ((short)Domain.Enums.Categories.PayType))
        {
            var hasCost = await uow.Costs.AnyAsync(x => x.PayTypeId == item.Id, cancellationToken);
            if (hasCost)
            {
                return Result<Guid>.Failed("برای این طریقه پرداخت در هزینه ها اطلاعات ثبت شده است امکان حذف وجود ندارد!");
            }
            //TODO:::
            //          IF EXISTS(SELECT 1 FROM dbo.Vi_FactorPaid WHERE FP_PaidType = @Id)

            //              begin
            //                  SET @Message = N'برای این طریقه پرداخت در پرداختی فاکتور اطلاعات ثبت شده است امکان حذف وجود ندارد'

            //                  SET @HasError = 1

            //                  RETURN  0

            //              END
        }

        uow.Items.Remove(item);

        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}

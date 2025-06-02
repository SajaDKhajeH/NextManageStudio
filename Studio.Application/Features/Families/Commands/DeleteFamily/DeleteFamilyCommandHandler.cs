namespace Studio.Application.Features.Families.Commands.DeleteFamily;

public class DeleteFamilyCommandHandler(IStudioUnitOfWork uow)
 : IRequestHandler<DeleteFamilyCommand, Result>
{
    public async Task<Result> Handle(DeleteFamilyCommand request, CancellationToken cancellationToken = default)
    {
        var family = await uow.Families.FindAsync(request.FamilyId, cancellationToken);
        if (family == null)
        {
            return Result.Failed("خانواده با این شناسه یافت نشد!");
        }

        bool hasInvoice = await uow.Invoices.AnyAsync(x => x.FamilyId == request.FamilyId, cancellationToken);
        if (hasInvoice)
        {
            return Result.Failed("برای این خانواه فاکتور ثبت شده است اجازه حذف ندارید");
        }

        bool hasSchedule = await uow.Schedules.AnyAsync(x => x.FamilyId == request.FamilyId, cancellationToken);
        if (hasSchedule)
        {
            return Result.Failed("برای این خانواه درخواست ثبت شده است اجازه حذف ندارید");
        }

        uow.Families.Remove(family);

        var saveResults = await uow.SaveChangesAsync(cancellationToken);
        if (!saveResults.Success)
        {
            return Result.Failed(saveResults.Message);
        }

        return Result.Ok();
    }
}
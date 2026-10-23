namespace Studio.Application.Features.Families.Commands.DeleteFamily;

public class DeleteFamilyCommandHandler(IStudioUnitOfWork uow)
 : IRequestHandler<DeleteFamilyCommand, Result>
{
    public async Task<Result> Handle(DeleteFamilyCommand request, CancellationToken ct)
    {
        var family = await uow.Families.FindAsync(request.FamilyId, ct);
        if (family == null)
        {
            return Result.Failed("خانواده با این شناسه یافت نشد!");
        }

        bool hasInvoice = await uow.Invoices.AnyAsync(x => x.FamilyId == request.FamilyId, ct);
        if (hasInvoice)
        {
            return Result.Failed("برای این خانواده فاکتور ثبت شده است اجازه حذف ندارید");
        }

        bool hasSchedule = await uow.Schedules.AnyAsync(x => x.FamilyId == request.FamilyId, ct);
        if (hasSchedule)
        {
            return Result.Failed("برای این خانواده درخواست ثبت شده است اجازه حذف ندارید");
        }

        bool hasProject = await uow.Projects.AnyAsync(x => x.FamilyId == request.FamilyId, ct);
        if (hasProject)
        {
            return Result.Failed("برای این خانواده پروژه ثبت شده است اجازه حذف ندارید");
        }

        uow.Families.Remove(family);

        var saveResults = await uow.SaveChangesAsync(ct);
        if (!saveResults.Success)
        {
            return Result.Failed(saveResults.Message);
        }

        return Result.Ok();
    }
}
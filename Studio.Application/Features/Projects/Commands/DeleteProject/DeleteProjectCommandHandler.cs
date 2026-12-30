namespace Studio.Application.Features.Projects.Commands.DeleteProject;

public class DeleteProjectCommandHandler(
    IStudioUnitOfWork uow, IProjectAccessService projectAccess, ProjectPhotos.IProjectPhotoStore photoStore
    ) : IRequestHandler<DeleteProjectCommand, Result>
{
    public async Task<Result> Handle(DeleteProjectCommand request, CancellationToken ct)
    {
        var project = await uow.Projects
            .Include(p => p.ProjectProjectTypes)
            .Where(p => p.Id == request.Id)
            .SingleOrDefaultAsync(ct);

        if (project == null)
        {
            return Result.Failed("پروژه ای با این شناسه یافت نشد!");
        }

        bool hasInvoice = await uow.Invoices.AnyAsync(x => x.ProjectId == request.Id, ct);
        if (hasInvoice)
        {
            return Result.Failed("برای این پروژه فاکتور ثبت شده است اجازه حذف وجود ندارد");
        }

        bool hasTransaction = await uow.Transactions.AnyAsync(x => x.ProjectId == request.Id, ct);
        if (hasTransaction)
        {
            return Result.Failed("برای این پروژه تراکنش ثبت شده است اجازه حذف وجود ندارد");
        }

        if (await uow.Costs.AnyAsync(x => x.ProjectId == request.Id, ct))
            return Result.Failed("برای این پروژه هزینه ثبت شده است. اول در صفحهٔ هزینه‌ها پروژهٔ آن هزینه را خالی کنید");

        // The files are on the studio's own host and count against its space.
        if (await photoStore.AnyOfProjectAsync(request.Id, ct))
            return Result.Failed("این پروژه عکس آپلودشده دارد. اول عکس‌های آن را حذف کنید");

        // SEC-P04: shared project-type access rule.
        var access = await projectAccess.CanUseProjectTypesAsync(project.ProjectProjectTypes.Select(x => x.ProjectTypeId), ct);
        if (!access.Success)
            return access;


        uow.Projects.Remove(project);

        var result = await uow.SaveChangesAsync(ct);
        return result;
    }
}

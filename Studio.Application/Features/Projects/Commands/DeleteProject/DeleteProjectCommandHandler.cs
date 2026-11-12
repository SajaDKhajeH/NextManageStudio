using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Commands.DeleteProject;

public class DeleteProjectCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService,
    Features.Projects.IProjectAccessService projectAccess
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

        // SEC-P04: shared project-type access rule.
        var access = await projectAccess.CanUseProjectTypesAsync(project.ProjectProjectTypes.Select(x => x.ProjectTypeId), ct);
        if (!access.Success)
            return access;


        uow.Projects.Remove(project);

        var result = await uow.SaveChangesAsync(ct);
        return result;
    }
}

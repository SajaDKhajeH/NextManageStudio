using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Commands.DeleteProject;

public class DeleteProjectCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService
    ) : IRequestHandler<DeleteProjectCommand, Result>
{
    public async Task<Result> Handle(DeleteProjectCommand request, CancellationToken ct)
    {
        var project = await uow.Projects.FindAsync(request.Id, ct);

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

        if (currentUserService.Role != Domain.Enums.Roles.Admin)
        {
            //TODO:
            //var userRoleId = currentUserService.UserRoleId;
            //var ptojectTypesHasAccess = await uow.DataPermissions
            //    .AsNoTracking()
            //    .Where(x => x.UserRoleId == userRoleId && x.Category == DataPermissionCategories.ProjectType)
            //    .Select(x => new { x.RowId, x.CanView })
            //    .ToListAsync(ct);

            //var projectTypeAccess = ptojectTypesHasAccess
            //    .Where(x => x.RowId == project.ProjectTypeId)
            //    .Single();

            //if (!projectTypeAccess.CanView)
            //{
            //    return Result<long>.Failed("شما مجوز حذف این نوع پروژه را ندارید!");
            //}
        }


        uow.Projects.Remove(project);

        var result = await uow.SaveChangesAsync(ct);
        return result;
    }
}

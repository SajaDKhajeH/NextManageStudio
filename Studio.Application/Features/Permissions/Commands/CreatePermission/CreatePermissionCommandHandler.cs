using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Permissions;

namespace Studio.Application.Features.Permissions.Commands.CreatePermission;

/// <summary>
/// Replaces the page permissions of one user-role. SEC-A03/SEC-A04: the user-role must belong to the current tenant
/// (tenant-filtered lookup in the guard → <c>NotFound</c>), the actor must be allowed to manage it, and every page id
/// must exist. Applied as a diff, so unchanged grants keep their creation info.
/// </summary>
public class CreatePermissionCommandHandler(
    ICurrentTenantService tenantService,
    IStudioUnitOfWork uow,
    Users.StaffManagement.IStaffManagementGuard guard
) : IRequestHandler<CreatePermissionCommand, Result>
{
    public async Task<Result> Handle(CreatePermissionCommand request,
                                           CancellationToken cancellationToken)
    {
        var requestedPages = (request.PageIds ?? []).Distinct().ToList();

        // SEC-A03: not your own role; Admin/Secretary roles only by an Admin; a Secretary adds only pages she has.
        // SEC-A04: also rejects a user-role of another tenant (UserRole is tenant-filtered).
        var allowed = await guard.CanSetPagesAsync(request.UserRoleId, requestedPages, cancellationToken);
        if (!allowed.Success)
            return allowed;

        var knownPages = await uow.Pages
            .Where(x => requestedPages.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        if (knownPages.Count != requestedPages.Count)
            return Result.Invalid("برخی از صفحات انتخاب شده معتبر نیستند");

        // Tenant-filtered (SEC-A04): only this tenant's grants for the user-role.
        var current = await uow.Permissions
            .Where(x => x.UserRoleId == request.UserRoleId)
            .ToListAsync(cancellationToken);

        uow.Permissions.RemoveRange(current.Where(x => !requestedPages.Contains(x.PageId)));

        var tenantId = tenantService.CurrentTenant.TenantId;
        uow.Permissions.AddRange(requestedPages
            .Where(pageId => current.All(x => x.PageId != pageId))
            .Select(pageId => new Permission
            {
                TenantId = tenantId,
                PageId = pageId,
                UserRoleId = request.UserRoleId
            }));

        return await uow.SaveChangesAsync(cancellationToken);
    }
}

using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Permissions;

namespace Studio.Application.Features.Permissions.Commands.CreatePermission;

public class CreatePermissionCommandHandler(
    ICurrentTenantService tenantService,
    IStudioUnitOfWork uow,
    Users.StaffManagement.IStaffManagementGuard guard
): IRequestHandler<CreatePermissionCommand, Result>
{
    public async Task<Result> Handle(CreatePermissionCommand request,
                                           CancellationToken cancellationToken)
    {
        // SEC-A03: not your own role; Admin/Secretary roles only by an Admin; a Secretary adds only pages she has.
        // Also rejects a user-role of another tenant (UserRole is tenant-filtered).
        var allowed = await guard.CanSetPagesAsync(request.UserRoleId, request.PageIds ?? [], cancellationToken);
        if (!allowed.Success)
            return allowed;

        var tenantId = tenantService.CurrentTenant.TenantId;
        var createPermissions = request.PageIds.Select(x => new Permission
        {
            TenantId = tenantId,
            PageId = x,
            UserRoleId = request.UserRoleId
        });
        var deletePermissions = uow.Permissions.Where(x => x.TenantId == tenantId && x.UserRoleId == request.UserRoleId);
        uow.Permissions.RemoveRange(deletePermissions);
        uow.Permissions.AddRange(createPermissions);
        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}

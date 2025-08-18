using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Permissions;

namespace Studio.Application.Features.Permissions.Commands.CreatePermission;

public class CreatePermissionCommandHandler(ICurrentTenantService tenantService,
    ICurrentUserService currentUserService,
    IStudioUnitOfWork uow)
      : IRequestHandler<CreatePermissionCommand, Result>
{
    public async Task<Result> Handle(CreatePermissionCommand request,
                                           CancellationToken cancellationToken)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var userId = currentUserService.UserId;
        var createPermissions = request.PageIds.Select(x => new Permission
        {
            TenantId = tenantId,
            CreationBy = userId,
            CreationTime = DateTime.Now,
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

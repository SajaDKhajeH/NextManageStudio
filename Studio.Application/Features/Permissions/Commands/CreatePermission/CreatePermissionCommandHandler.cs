using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Permissions;

namespace Studio.Application.Features.Permissions.Commands.CreatePermission;

public class CreatePermissionCommandHandler(ITenantService tenantService,
    ICurrentUserService currentUserService,
    IStudioUnitOfWork unitOfWork)
      : IRequestHandler<CreatePermissionCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = unitOfWork;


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
            UserId = request.PersonId
        });
        var deletePermissions = _uow.Permissions.Where(x => x.TenantId == tenantId && x.UserId == request.PersonId);
        _uow.Permissions.RemoveRange(deletePermissions);
        _uow.Permissions.AddRange(createPermissions);
        await _uow.SaveChangesAsync(cancellationToken);
        var result = await _uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}

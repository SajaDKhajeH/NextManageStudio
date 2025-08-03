namespace Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

public class AssignDataPermissionCommandHandler(IStudioUnitOfWork uow)
: IRequestHandler<AssignDataPermissionCommand, Result>
{
    public async Task<Result> Handle(AssignDataPermissionCommand request, CancellationToken cancellationToken = default)
    {
        var permissions = await uow.DataPermissions
            .Where(x => x.UserRoleId == request.UserRoleId)
            .ToListAsync(cancellationToken);

        foreach (var permission in request.Data.Where(x => x.Id == null))
        {
            var p = new Domain.Entities.Permissions.DataPermission
            {
                RowId = permission.RowId,
                Category = Domain.Enums.DataPermissionCategories.ProjectType,
                UserRoleId = request.UserRoleId,
                CanView = permission.CanView,
                CanGoNext = permission.CanGoNext,
                CanGoPre = permission.CanGoPre,
            };
            uow.DataPermissions.Add(p);
        }

        var requestPermissions = request.Data.Where(x => x.Id.HasValue).ToList();
        foreach (var permission in permissions)
        {
            var requestPermission = request.Data.SingleOrDefault(x => x.Id == permission.Id);
            if (requestPermission == null)
            {
                uow.DataPermissions.Remove(permission);
                continue;
            }


            permission.CanView = permission.CanGoPre;
            permission.CanGoNext = permission.CanGoPre;
            permission.CanGoPre = permission.CanGoPre;
            uow.DataPermissions.Update(permission);
        }

        var res = await uow.SaveChangesAsync(cancellationToken);
        return res;
    }
}

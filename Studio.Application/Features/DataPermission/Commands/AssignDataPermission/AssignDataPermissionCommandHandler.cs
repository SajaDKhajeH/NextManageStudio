namespace Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

public class AssignDataPermissionCommandHandler(IStudioUnitOfWork uow)
: IRequestHandler<AssignDataPermissionCommand, Result>
{
    public async Task<Result> Handle(AssignDataPermissionCommand request, CancellationToken cancellationToken = default)
    {
        if (!request.Category.HasValue)
        {
            return Result.Failed("دسته بندی نامشخص است!");
        }

        var permissions = await uow.DataPermissions
            .Where(x => x.UserRoleId == request.UserRoleId && x.Category == request.Category)
            .ToListAsync(cancellationToken);

        foreach (var permission in request.Data.Where(x => x.Id == null))
        {
            var p = new Domain.Entities.Permissions.DataPermission
            {
                RowId = permission.RowId,
                Category = request.Category.Value,
                UserRoleId = request.UserRoleId,
                CanView = permission.CanView,
                CanGoNext = permission.CanGoNext,
                CanGoPre = permission.CanGoPre,
            };
            uow.DataPermissions.Add(p);
        }

        var requestPermissions = request.Data.Where(x => x.Id.HasValue).ToList();
        foreach (var requestPermission in requestPermissions)
        {
            var permission = permissions.SingleOrDefault(x => x.Id == requestPermission.Id);
            if (permission == null)
            {
                uow.DataPermissions.Remove(permission);
                continue;
            }


            permission.CanView = requestPermission.CanView;
            permission.CanGoNext = requestPermission.CanGoNext;
            permission.CanGoPre = requestPermission.CanGoPre;
            uow.DataPermissions.Update(permission);
        }

        var res = await uow.SaveChangesAsync(cancellationToken);
        return res;
    }
}

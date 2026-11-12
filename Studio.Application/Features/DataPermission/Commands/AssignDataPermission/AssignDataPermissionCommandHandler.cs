namespace Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

public class AssignDataPermissionCommandHandler(IStudioUnitOfWork uow, Users.StaffManagement.IStaffManagementGuard guard)
: IRequestHandler<AssignDataPermissionCommand, Result>
{
    public async Task<Result> Handle(AssignDataPermissionCommand request, CancellationToken ct)
    {
        if (!request.Category.HasValue)
        {
            return Result.Failed("دسته بندی نامشخص است!");
        }

        // SEC-A03: not your own role; Admin/Secretary roles only by an Admin; a Secretary grants at most her own discount.
        var allowed = await guard.CanSetDataPermissionsAsync(
            request.UserRoleId,
            request.Category.Value,
            (request.Data ?? []).Select(x => (x.Id, x.RowId, x.DiscountPercent)).ToList(),
            ct);
        if (!allowed.Success)
            return allowed;

        var permissions = await uow.DataPermissions
            .Where(x => x.UserRoleId == request.UserRoleId && x.Category == request.Category)
            .ToListAsync(ct);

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
                DiscountPercent = permission.DiscountPercent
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
            permission.DiscountPercent = requestPermission.DiscountPercent;
        }

        var res = await uow.SaveChangesAsync(ct);
        return res;
    }
}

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

        // APP-003: only this user-role's rows of this category (tenant-filtered). Each posted entry is an upsert: matched
        // by its id, else by its row; a stale/foreign id can neither crash the save (the old Remove(null)) nor create a
        // duplicate, and two entries for one row collapse to the last one.
        var permissions = await uow.DataPermissions
            .Where(x => x.UserRoleId == request.UserRoleId && x.Category == request.Category)
            .ToListAsync(ct);

        foreach (var requested in request.Data ?? [])
        {
            var permission = permissions.FirstOrDefault(x => requested.Id != null && x.Id == requested.Id)
                             ?? permissions.FirstOrDefault(x => x.RowId == requested.RowId);
            if (permission == null)
            {
                permission = new Domain.Entities.Permissions.DataPermission
                {
                    RowId = requested.RowId,
                    Category = request.Category.Value,
                    UserRoleId = request.UserRoleId
                };
                uow.DataPermissions.Add(permission);
                permissions.Add(permission);
            }

            permission.CanView = requested.CanView;
            permission.CanGoNext = requested.CanGoNext;
            permission.CanGoPre = requested.CanGoPre;
            permission.DiscountPercent = requested.DiscountPercent;
        }

        var res = await uow.SaveChangesAsync(ct);
        return res;
    }
}

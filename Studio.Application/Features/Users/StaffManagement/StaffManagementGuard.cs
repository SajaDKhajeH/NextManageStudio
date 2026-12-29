using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Users.StaffManagement;

using Roles = Studio.Domain.Enums.Roles; // Features.Roles (namespace) would shadow the enum

/// <summary>Loads the facts for <see cref="StaffManagementRules"/> and applies them for the current user (SEC-A03).</summary>
public interface IStaffManagementGuard
{
    /// <summary>Edit a user's profile (allowSelf) or act on the account (no self).</summary>
    Task<Result> CanManageUserAsync(long targetUserId, bool allowSelf, CancellationToken ct);

    /// <summary>Replace the target's roles with <paramref name="requestedRoles"/>.</summary>
    Task<Result> CanAssignRolesAsync(long targetUserId, IReadOnlyCollection<Roles> requestedRoles, CancellationToken ct);

    /// <summary>Deactivate or delete the target (never yourself, never the last active Admin).</summary>
    Task<Result> CanRemoveUserAsync(long targetUserId, CancellationToken ct);

    /// <summary>Change page permissions of a user-role.</summary>
    Task<Result> CanSetPagesAsync(long targetUserRoleId, IReadOnlyCollection<short> requestedPages, CancellationToken ct);

    /// <summary>Change data permissions (steps / project types / statuses, incl. discount) of a user-role.</summary>
    Task<Result> CanSetDataPermissionsAsync(
        long targetUserRoleId,
        DataPermissionCategories category,
        IReadOnlyCollection<(long? ExistingId, long RowId, decimal? DiscountPercent)> requested,
        CancellationToken ct);
}

public sealed class StaffManagementGuard(IStudioUnitOfWork uow, ICurrentUserService currentUser) : IStaffManagementGuard
{
    private bool ActorIsAdmin => currentUser.Role == Roles.Admin;

    public async Task<Result> CanManageUserAsync(long targetUserId, bool allowSelf, CancellationToken ct)
    {
        if (!await uow.Users.AnyAsync(x => x.Id == targetUserId, ct))
            return Result.NotFound("کاربر با این شناسه یافت نشد!");

        var roles = await ActiveRolesAsync(targetUserId, ct);
        return StaffManagementRules.CheckManageUser(ActorIsAdmin, currentUser.UserId, targetUserId, roles, allowSelf);
    }

    public async Task<Result> CanAssignRolesAsync(long targetUserId, IReadOnlyCollection<Roles> requestedRoles, CancellationToken ct)
    {
        var permission = StaffManagementRules.CheckRoleChangePermission(ActorIsAdmin,
            ActorIsAdmin || await uow.Permissions.AnyAsync(
                x => x.UserRoleId == currentUser.UserRoleId && x.PageId == (short)Pages.Personnel, ct));
        if (!permission.Success)
            return permission;

        var manage = await CanManageUserAsync(targetUserId, allowSelf: false, ct);
        if (!manage.Success)
            return manage;

        var grant = StaffManagementRules.CheckGrantRoles(ActorIsAdmin, requestedRoles);
        if (!grant.Success)
            return grant;

        var isActiveAdmin = await IsActiveAdminAsync(targetUserId, ct);
        return StaffManagementRules.CheckKeepsAnAdmin(
            isActiveAdmin, requestedRoles.Contains(Roles.Admin), await OtherActiveAdminsAsync(targetUserId, ct));
    }

    public async Task<Result> CanRemoveUserAsync(long targetUserId, CancellationToken ct)
    {
        var manage = await CanManageUserAsync(targetUserId, allowSelf: false, ct);
        if (!manage.Success)
            return manage;

        return StaffManagementRules.CheckKeepsAnAdmin(
            await IsActiveAdminAsync(targetUserId, ct), targetRemainsActiveAdmin: false, await OtherActiveAdminsAsync(targetUserId, ct));
    }

    public async Task<Result> CanSetPagesAsync(long targetUserRoleId, IReadOnlyCollection<short> requestedPages, CancellationToken ct)
    {
        var target = await ManageUserRoleAsync(targetUserRoleId, ct);
        if (!target.Success)
            return target;
        if (ActorIsAdmin)
            return Result.Ok();

        var actorPages = (await uow.Permissions
            .Where(x => x.UserRoleId == currentUser.UserRoleId)
            .Select(x => x.PageId)
            .ToListAsync(ct)).ToHashSet();
        var targetPages = (await uow.Permissions
            .Where(x => x.UserRoleId == targetUserRoleId)
            .Select(x => x.PageId)
            .ToListAsync(ct)).ToHashSet();

        return StaffManagementRules.CheckNewPages(ActorIsAdmin, actorPages, targetPages, requestedPages);
    }

    public async Task<Result> CanSetDataPermissionsAsync(
        long targetUserRoleId,
        DataPermissionCategories category,
        IReadOnlyCollection<(long? ExistingId, long RowId, decimal? DiscountPercent)> requested,
        CancellationToken ct)
    {
        var target = await ManageUserRoleAsync(targetUserRoleId, ct);
        if (!target.Success)
            return target;
        if (ActorIsAdmin)
            return Result.Ok();

        var actorDiscounts = await uow.DataPermissions
            .Where(x => x.UserRoleId == currentUser.UserRoleId && x.Category == category)
            .Select(x => new { x.RowId, x.DiscountPercent })
            .ToListAsync(ct);
        var targetDiscounts = await uow.DataPermissions
            .Where(x => x.UserRoleId == targetUserRoleId && x.Category == category)
            .Select(x => new { x.Id, x.DiscountPercent })
            .ToListAsync(ct);

        foreach (var (existingId, rowId, discount) in requested)
        {
            var current = existingId is { } id ? targetDiscounts.FirstOrDefault(x => x.Id == id)?.DiscountPercent : null;
            var own = actorDiscounts.Where(x => x.RowId == rowId).Max(x => x.DiscountPercent);
            var check = StaffManagementRules.CheckDiscount(ActorIsAdmin, own, current, discount);
            if (!check.Success)
                return check;
        }
        return Result.Ok();
    }

    /// <summary>The user-role must exist in this tenant and its user must be manageable (never your own).</summary>
    private async Task<Result> ManageUserRoleAsync(long userRoleId, CancellationToken ct)
    {
        var userId = await uow.UserRoles
            .Where(x => x.Id == userRoleId)
            .Select(x => (long?)x.UserId)
            .SingleOrDefaultAsync(ct);
        if (userId == null)
            return Result.NotFound("نقش کاربر یافت نشد");

        return await CanManageUserAsync(userId.Value, allowSelf: false, ct);
    }

    private async Task<IReadOnlyCollection<Roles>> ActiveRolesAsync(long userId, CancellationToken ct)
        => (await uow.UserRoles
                .Where(x => x.UserId == userId && x.Active)
                .Select(x => x.RoleId)
                .ToListAsync(ct))
            .Select(x => (Roles)x)
            .ToList();

    private Task<bool> IsActiveAdminAsync(long userId, CancellationToken ct)
        => uow.UserRoles.AnyAsync(x => x.UserId == userId && x.Active && x.RoleId == (byte)Roles.Admin && x.User.Active, ct);

    private Task<int> OtherActiveAdminsAsync(long excludedUserId, CancellationToken ct)
        => uow.UserRoles
            .Where(x => x.UserId != excludedUserId && x.Active && x.RoleId == (byte)Roles.Admin && x.User.Active)
            .Select(x => x.UserId)
            .Distinct()
            .CountAsync(ct);
}

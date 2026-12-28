namespace Studio.Application.Features.Users.StaffManagement;

using Roles = Studio.Domain.Enums.Roles; // Features.Roles (namespace) would shadow the enum

/// <summary>
/// Who may manage which staff (SEC-A03, owner decision "junior staff only"). Pure rules — the data is loaded by
/// <see cref="StaffManagementGuard"/>.
/// <list type="bullet">
/// <item>An Admin may manage every user.</item>
/// <item>Anyone else (in practice a Secretary) may manage only users holding none of <see cref="ProtectedRoles"/>, may
/// not grant those roles, may change roles only with the staff-management page, and may grant only pages and discounts she holds herself — so she cannot escalate through an
/// account she manages.</item>
/// <item>Nobody may change their own roles or permissions, or deactivate / delete themselves.</item>
/// <item>The last active Admin of a tenant cannot be demoted, deactivated or deleted.</item>
/// </list>
/// </summary>
public static class StaffManagementRules
{
    /// <summary>Roles only an Admin may grant, and whose holders only an Admin may manage.</summary>
    public static readonly IReadOnlyCollection<Roles> ProtectedRoles = [Roles.Admin, Roles.Secretary];

    public static Result CheckManageUser(
        bool actorIsAdmin, long actorUserId, long targetUserId, IReadOnlyCollection<Roles> targetActiveRoles, bool allowSelf)
    {
        if (actorUserId == targetUserId)
            return allowSelf ? Result.Ok() : Result.Forbidden("امکان تغییر نقش، دسترسی یا وضعیت حساب خودتان وجود ندارد");

        if (!actorIsAdmin && targetActiveRoles.Any(ProtectedRoles.Contains))
            return Result.Forbidden("فقط مدیر سیستم می‌تواند حساب مدیر یا منشی را مدیریت کند");

        return Result.Ok();
    }

    /// <summary>Changing anyone's roles needs the staff-management page, not only the secretary role.</summary>
    public static Result CheckRoleChangePermission(bool actorIsAdmin, bool actorHasPersonnelPage)
        => actorIsAdmin || actorHasPersonnelPage
            ? Result.Ok()
            : Result.Forbidden("برای تغییر نقش پرسنل، دسترسی به صفحه «مدیریت پرسنل» لازم است");

    public static Result CheckGrantRoles(bool actorIsAdmin, IEnumerable<Roles> requestedRoles)
    {
        if (!actorIsAdmin && requestedRoles.Any(ProtectedRoles.Contains))
            return Result.Forbidden("فقط مدیر سیستم می‌تواند نقش مدیر یا منشی را اعطا کند");

        return Result.Ok();
    }

    /// <summary>Blocks removing the tenant's last active Admin (demote, deactivate or delete).</summary>
    public static Result CheckKeepsAnAdmin(bool targetIsActiveAdmin, bool targetRemainsActiveAdmin, int otherActiveAdmins)
    {
        if (targetIsActiveAdmin && !targetRemainsActiveAdmin && otherActiveAdmins == 0)
            return Result.Conflict("حداقل یک مدیر فعال باید در سیستم باقی بماند");

        return Result.Ok();
    }

    /// <summary>
    /// A non-Admin may only add pages she can open herself; pages the target already has may stay (or be removed).
    /// </summary>
    public static Result CheckNewPages(
        bool actorIsAdmin, IReadOnlySet<short> actorPages, IReadOnlySet<short> targetPages, IEnumerable<short> requestedPages)
    {
        if (actorIsAdmin)
            return Result.Ok();

        var notAllowed = requestedPages.Where(p => !targetPages.Contains(p) && !actorPages.Contains(p)).Distinct().ToList();
        return notAllowed.Count == 0
            ? Result.Ok()
            : Result.Forbidden("شما فقط صفحاتی را می‌توانید اعطا کنید که خودتان به آن‌ها دسترسی دارید");
    }

    /// <summary>
    /// A non-Admin may not <b>raise</b> a discount above her own for the same row (missing own row = 0%, as invoices
    /// treat it). Keeping or lowering the current value is always allowed, so forms can echo what an Admin set.
    /// </summary>
    public static Result CheckDiscount(bool actorIsAdmin, decimal? actorDiscount, decimal? currentDiscount, decimal? requestedDiscount)
    {
        var requested = requestedDiscount ?? 0;
        if (actorIsAdmin || requested <= (currentDiscount ?? 0))
            return Result.Ok();

        return requested <= (actorDiscount ?? 0)
            ? Result.Ok()
            : Result.Forbidden($"حداکثر درصد تخفیفی که می‌توانید اعطا کنید {actorDiscount ?? 0}% است");
    }
}

using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts;

/// <summary>
/// Server-side authorization of the Alert Center. Admin: everything. Secretary: needs the «مرکز هشدارها» page permission to
/// view/act, the «مدیریت قوانین و تنظیمات هشدار» permission to manage (grantable by the admin), and the customer-balances
/// page permission to see finance alerts. Designer and editor: the alerts of their own work, no permission needed (it is
/// their own work), never finance, never managing. The frontend role gate is only UX.
/// </summary>
public interface IAlertAccess
{
    /// <summary>The viewer, or null when the caller may not use the Alert Center at all.</summary>
    Task<AlertViewer> GetViewerAsync(CancellationToken ct);
}

public sealed class AlertAccess(IStudioUnitOfWork uow, ICurrentUserService currentUser) : IAlertAccess
{
    public async Task<AlertViewer> GetViewerAsync(CancellationToken ct)
    {
        if (currentUser.Role == Domain.Enums.Roles.Admin)
            return new AlertViewer(currentUser.UserId, true, true, true);
        if (currentUser.Role is Domain.Enums.Roles.Designer or Domain.Enums.Roles.Editor)
            return new AlertViewer(currentUser.UserId, false, false, false, OwnOnly: true);
        if (currentUser.Role != Domain.Enums.Roles.Secretary)
            return null;

        var userRoleId = currentUser.UserRoleId;
        var pages = await uow.Permissions.AsNoTracking()
            .Where(x => x.UserRoleId == userRoleId)
            .Select(x => x.PageId).ToListAsync(ct);

        if (!pages.Contains((short)Pages.AlertCenter))
            return null;
        return new AlertViewer(currentUser.UserId, false,
            pages.Contains((short)Pages.CustomerBalances), pages.Contains((short)Pages.AlertSettings));
    }
}

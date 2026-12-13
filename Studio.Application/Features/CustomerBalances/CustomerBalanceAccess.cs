using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.CustomerBalances;

/// <summary>
/// Who may use the customer-balances page's use cases: Admin, or a Secretary granted the page. The role gate of the
/// controller alone would let every secretary call the API; the menu is only UX.
/// </summary>
public static class CustomerBalanceAccess
{
    public const string ForbiddenMessage = "شما به صفحه‌ی بدهکاران و بستانکاران دسترسی ندارید";

    public static async Task<bool> IsAllowedAsync(IStudioUnitOfWork uow, ICurrentUserService currentUser, CancellationToken ct)
    {
        if (currentUser.Role == Domain.Enums.Roles.Admin)
            return true;
        if (currentUser.Role != Domain.Enums.Roles.Secretary)
            return false;

        var userRoleId = currentUser.UserRoleId;
        return await uow.Permissions.AnyAsync(
            x => x.UserRoleId == userRoleId && x.PageId == (short)Pages.CustomerBalances, ct);
    }
}

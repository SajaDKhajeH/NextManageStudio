using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.CustomerProfile;

/// <summary>
/// Who may open the customer profile. Admin: always. Secretary: needs the «پرونده مشتری» page grant. Everyone else: never.
/// The frontend only hides links; both profile endpoints check this again.
/// </summary>
public interface ICustomerProfileAccess
{
    Task<bool> CanViewAsync(CancellationToken ct);
}

public sealed class CustomerProfileAccess(IStudioUnitOfWork uow, ICurrentUserService currentUser) : ICustomerProfileAccess
{
    private bool? _canView; // scoped: one check per request, whatever the number of rows

    public async Task<bool> CanViewAsync(CancellationToken ct)
    {
        if (_canView is { } cached)
            return cached;
        var role = currentUser.Role;
        if (role == Domain.Enums.Roles.Admin)
            return (_canView = true).Value;
        if (role != Domain.Enums.Roles.Secretary)
            return (_canView = false).Value;
        var userRoleId = currentUser.UserRoleId;
        return (_canView = await uow.Permissions.AsNoTracking()
            .AnyAsync(x => x.UserRoleId == userRoleId && x.PageId == (short)Pages.CustomerProfile, ct)).Value;
    }
}

using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Extentions;

namespace Studio.Application.Features.Authentication;

using Roles = Studio.Domain.Enums.Roles; // Features.Roles (namespace) would shadow the enum

/// <summary>
/// The roles a person may sign in with, in one place for the sign-in, the role picker, the refresh and the role switch.
/// </summary>
public static class LoginRoles
{
    /// <summary>
    /// Leaves out the roles without a login (<see cref="Domain.Enums.LoginScope.None"/>). Someone who has only such roles
    /// keeps them for now: refusing them is a later stage.
    /// </summary>
    public static List<LoginUserRoleDto> Offered(IReadOnlyCollection<LoginUserRoleDto> active)
    {
        var offered = active.Where(x => ((Roles)x.Id).LoginScope() != Domain.Enums.LoginScope.None).ToList();
        return offered.Count > 0 ? offered : active.ToList();
    }
}

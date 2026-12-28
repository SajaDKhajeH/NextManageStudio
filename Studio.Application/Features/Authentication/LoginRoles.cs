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
    /// Someone with a full role is offered only those. Photographer and videographer open the same page, so somebody with
    /// both is offered one and never has to choose. Someone who has only roles without a login keeps them for now: refusing
    /// them is a later stage.
    /// </summary>
    /// <param name="wanted">The role asked for or in use, so that it wins over the other limited one.</param>
    public static List<LoginUserRoleDto> Offered(IReadOnlyCollection<LoginUserRoleDto> active, Func<LoginUserRoleDto, bool> wanted = null)
    {
        List<LoginUserRoleDto> Of(Domain.Enums.LoginScope scope) => active.Where(x => ((Roles)x.Id).LoginScope() == scope).ToList();
        var full = Of(Domain.Enums.LoginScope.Full);
        if (full.Count > 0)
            return full;
        var limited = Of(Domain.Enums.LoginScope.Limited);
        return limited.Count > 0
            ? [limited.FirstOrDefault(x => wanted?.Invoke(x) == true) ?? limited.MinBy(x => x.Id)]
            : active.ToList();
    }
}

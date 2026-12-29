using Studio.Domain.Enums;
using Studio.Domain.Extentions;
using System.Security.Claims;

namespace Studio.Api.Authorization;

/// <summary>
/// What a role with a limited login (<see cref="LoginScope.Limited"/>: photographer, videographer) may call, whatever the
/// action's own attributes say. Deny by default: an action that is not listed here is refused, a new one included.
/// Names are <c>Controller.Action</c>. Nothing here may return money, a family's phone number, the office's free text or another person's work.
/// </summary>
public static class LimitedAccess
{
    public const string Message = "این بخش برای نقش شما در دسترس نیست";

    public static readonly IReadOnlySet<string> Allowed = new HashSet<string>(StringComparer.Ordinal)
    {
        // Their own desk.
        "MyDesk.Week", "MyDesk.Followups", "MyDesk.CompleteFollowup",
        // Their own account: password, second factor, sign-ins and the switch to another role of theirs.
        "Authentication.ChangePassword",
        "Session.Roles", "Session.SwitchRole", "Session.List", "Session.RecentSignIns", "Session.Revoke", "Session.RevokeAll",
        // The way out of a support session that opened the desk as this person.
        "Session.EndImpersonation",
        "TwoFactor.Status", "TwoFactor.Setup", "TwoFactor.Confirm", "TwoFactor.Disable", "TwoFactor.RegenerateRecoveryCodes"
    };

    public static bool IsLimited(ClaimsPrincipal user)
        => user.FindAll(ClaimTypes.Role).Any(x => Enum.TryParse<Roles>(x.Value, out var role) && role.LoginScope() == LoginScope.Limited);

    public static bool IsAllowed(ClaimsPrincipal user, string action) => !IsLimited(user) || Allowed.Contains(action);
}

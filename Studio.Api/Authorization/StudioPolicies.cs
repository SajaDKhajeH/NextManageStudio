using Studio.Api.Constants.Authentication;
using Studio.Shared.Constants;
using System.Security.Claims;

namespace Studio.Api.Authorization;

/// <summary>
/// Named authorization policies and the default/fallback policies (SEC-01).
/// <list type="bullet">
/// <item><b>Fallback</b> (endpoint has no authorization metadata at all) and <b>Default</b> (bare <c>[Authorize]</c>)
/// are both <see cref="Staff"/>: any endpoint is staff-only unless it opts out explicitly.</item>
/// <item>Public endpoints must say <c>[AllowAnonymous]</c>; customer endpoints must say
/// <c>[Authorize(Policy = StudioPolicies.Customer)]</c> or <see cref="StaffOrCustomer"/>.</item>
/// </list>
/// Do not put a bare class-level <c>[Authorize]</c> on a controller that has customer actions: it combines with the
/// action's policy (Staff AND Customer) and nobody can call the action.
/// </summary>
public static class StudioPolicies
{
    /// <summary>Authenticated staff user (any role except the OTP-issued <c>Customer</c> token).</summary>
    public const string Staff = "Staff";

    /// <summary>Customer token issued by the OTP login (<c>Customer</c> role, <c>UserRoleId = 0</c>).</summary>
    public const string Customer = "Customer";

    /// <summary>Staff or customer — for read-only lookups the customer panel shares with staff pages.</summary>
    public const string StaffOrCustomer = "StaffOrCustomer";

    /// <summary>Tenant administrator.</summary>
    public const string Admin = "Admin";

    /// <summary>A studio admin who is also on the server's platform allow-list (platform-wide data).</summary>
    public const string PlatformAdmin = "PlatformAdmin";

    /// <summary><c>UserRoleId</c> claim value carried by customer tokens (see <c>VerifyOTPCommandHandler</c>).</summary>
    internal const string CustomerUserRoleId = "0";

    public static void Configure(AuthorizationOptions options)
    {
        var staff = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(ctx => IsStaff(ctx.User))
            .Build();

        options.DefaultPolicy = staff;
        options.FallbackPolicy = staff;

        options.AddPolicy(Staff, staff);
        options.AddPolicy(Customer, policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(ctx => IsCustomer(ctx.User)));
        options.AddPolicy(StaffOrCustomer, policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(ctx => IsStaff(ctx.User) || IsCustomer(ctx.User)));
        options.AddPolicy(Admin, policy => policy
            .RequireAuthenticatedUser()
            .RequireRole(AuthRolesConstants.Admin));
        options.AddPolicy(PlatformAdmin, policy => policy
            .RequireAuthenticatedUser()
            .RequireRole(AuthRolesConstants.Admin)
            .AddRequirements(new PlatformAdminRequirement()));
    }

    private static bool IsCustomer(ClaimsPrincipal user)
        => user.IsInRole(AuthRolesConstants.Customer)
           && user.FindFirst(StudioClaimTypes.UserRoleId)?.Value == CustomerUserRoleId;

    private static bool IsStaff(ClaimsPrincipal user)
    {
        if (user.IsInRole(AuthRolesConstants.Customer))
            return false;

        var userRoleId = user.FindFirst(StudioClaimTypes.UserRoleId)?.Value;
        return user.HasClaim(c => c.Type == ClaimTypes.Role)
               && !string.IsNullOrEmpty(userRoleId)
               && userRoleId != CustomerUserRoleId;
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Studio.Api.Options;
using Studio.Shared.Constants;

namespace Studio.Api.Authorization;

/// <summary>The signed-in (tenant, user) pair is listed in <see cref="ReleaseNotesOptions.PlatformAdmins"/>.</summary>
public sealed class PlatformAdminRequirement : IAuthorizationRequirement;

public sealed class PlatformAdminHandler(IOptionsMonitor<ReleaseNotesOptions> options)
    : AuthorizationHandler<PlatformAdminRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PlatformAdminRequirement requirement)
    {
        if (int.TryParse(context.User.FindFirst(StudioClaimTypes.TenantId)?.Value, out var tenantId)
            && long.TryParse(context.User.FindFirst(StudioClaimTypes.UserId)?.Value, out var userId)
            && options.CurrentValue.PlatformAdmins.Any(x => x.TenantId == tenantId && x.UserId == userId))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

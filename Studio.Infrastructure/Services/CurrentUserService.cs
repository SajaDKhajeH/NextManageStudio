using Microsoft.AspNetCore.Http;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using System.Security.Claims;

namespace Studio.Infrastructure.Services;

/// <summary>
/// Reads the authenticated user from the validated JWT. Performs no database access, except a lightweight
/// display-name fallback for tokens issued before the <see cref="StudioClaimTypes.FullName"/> claim existed.
/// </summary>
public sealed class CurrentUserService(
    IHttpContextAccessor httpContextAccessor,
    ICurrentTenantService tenantService,
    IUserDisplayNameReader displayNameReader) : ICurrentUserService
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public long UserId => ReadLong(StudioClaimTypes.UserId);

    public long UserRoleId => ReadLong(StudioClaimTypes.UserRoleId);

    public Guid? SessionId => Guid.TryParse(User?.FindFirst(StudioClaimTypes.SessionId)?.Value, out var sid) ? sid : null;

    public string ImpersonatorUserName => User?.FindFirst(StudioClaimTypes.ImpersonatedBy)?.Value;

    public Roles Role =>
        Enum.TryParse<Roles>(User?.FindFirst(ClaimTypes.Role)?.Value, out var role) ? role : Roles.Unknown;

    public bool IsStaffTeam => Role is Roles.Admin or Roles.Secretary;

    public async Task<string> GetFullNameAsync(CancellationToken ct)
    {
        var claim = User?.FindFirst(StudioClaimTypes.FullName)?.Value;
        if (!string.IsNullOrWhiteSpace(claim))
            return claim;

        var userId = UserId;
        var tenantId = tenantService.CurrentTenant?.TenantId ?? 0;
        if (userId == 0 || tenantId == 0)
            return string.Empty;

        return await displayNameReader.GetFullNameAsync(userId, tenantId, ct);
    }

    private long ReadLong(string claimType)
        => long.TryParse(User?.FindFirst(claimType)?.Value, out var value) ? value : 0;
}

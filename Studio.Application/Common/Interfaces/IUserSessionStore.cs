
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Entities;

namespace Studio.Application.Common.Interfaces;

public sealed record SessionUser(long UserId, string UserName, string FullName, List<LoginUserRoleDto> Roles);

/// <summary>
/// Staff sessions and login tickets of the current tenant. <c>Add*</c> and <c>Stage*</c> only track changes, so they
/// commit in the caller's <c>SaveChangesAsync</c>; the other writes are single statements that apply at once.
/// </summary>
public interface IUserSessionStore
{
    /// <summary>One query: the user-role is active and the session is that role's, not revoked and not past its end.</summary>
    Task<bool> IsValidAsync(long userId, long userRoleId, Guid sid, DateTime utcNow, CancellationToken ct);

    /// <summary>The user with their active roles; null when the user is missing or inactive.</summary>
    Task<SessionUser> FindUserAsync(long userId, CancellationToken ct);

    void Add(UserSession session);
    Task<UserSession> FindByRefreshKeyAsync(string refreshKeyHash, CancellationToken ct);
    Task<List<UserSession>> ListActiveAsync(long userId, DateTime utcNow, CancellationToken ct);

    /// <summary>Replaces the secret only if it is still <paramref name="currentHash"/>: one of parallel refreshes wins.</summary>
    Task<bool> TryRotateAsync(long id, string currentHash, string nextHash, DateTime utcNow, DateTime idleExpiresUtc,
        CancellationToken ct);

    Task RevokeAsync(long id, string reason, DateTime utcNow, CancellationToken ct);

    Task<bool> StageRevokeAsync(long userId, Guid sid, string reason, DateTime utcNow, CancellationToken ct);

    /// <summary>
    /// Every session of the user (but <paramref name="exceptSid"/>) and every unused login ticket. Does nothing while
    /// sessions are switched off.
    /// </summary>
    Task StageRevokeAllAsync(long userId, Guid? exceptSid, string reason, DateTime utcNow, CancellationToken ct);

    void Add(LoginTicket ticket);
    Task<LoginTicket> FindTicketAsync(string tokenHash, DateTime utcNow, CancellationToken ct);

    /// <summary>True for exactly one caller.</summary>
    Task<bool> TryConsumeTicketAsync(long id, CancellationToken ct);
}

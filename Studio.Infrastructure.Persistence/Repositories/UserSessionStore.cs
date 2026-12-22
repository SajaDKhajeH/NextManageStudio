using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IUserSessionStore"/>
/// <remarks>Every query goes through the tenant filters of the context (<c>UseTenant</c> included).</remarks>
public sealed class UserSessionStore(StudioDbContext db, IOptionsMonitor<AuthSessionOptions> options) : IUserSessionStore
{
    public Task<bool> IsValidAsync(long userId, long userRoleId, Guid sid, DateTime utcNow, CancellationToken ct)
        => db.Set<UserRole>().AsNoTracking().AnyAsync(r =>
            r.Id == userRoleId && r.UserId == userId && r.Active && r.User.Active
            && db.Set<UserSession>().Any(s => s.Sid == sid && s.UserId == userId && s.UserRoleId == userRoleId
                                             && s.RevokedUtc == null && s.AbsoluteExpiresUtc > utcNow), ct);

    public Task<SessionUser> FindUserAsync(long userId, CancellationToken ct)
        => db.Set<User>().AsNoTracking()
            .Where(x => x.Id == userId && x.Active)
            .Select(x => new SessionUser(x.Id, x.UserName, x.FirstName + " " + x.LastName,
                x.UserRoles.Where(y => y.Active)
                    .Select(y => new LoginUserRoleDto { Id = y.RoleId, Title = y.Role.Title, Name = y.Role.Name, UserRoleId = y.Id })
                    .ToList()))
            .FirstOrDefaultAsync(ct);

    public void Add(UserSession session) => db.Set<UserSession>().Add(session);

    public Task<UserSession> FindByRefreshKeyAsync(string refreshKeyHash, CancellationToken ct)
        => db.Set<UserSession>().AsNoTracking().FirstOrDefaultAsync(x => x.RefreshKeyHash == refreshKeyHash, ct);

    public Task<List<UserSession>> ListActiveAsync(long userId, DateTime utcNow, CancellationToken ct)
        => db.Set<UserSession>().AsNoTracking()
            .Where(x => x.UserId == userId && x.RevokedUtc == null && x.ImpersonatorUserName == null // support sessions are not the user's
                        && x.IdleExpiresUtc > utcNow && x.AbsoluteExpiresUtc > utcNow)
            .OrderByDescending(x => x.LastSeenUtc)
            .ToListAsync(ct);

    public async Task<bool> TryRotateAsync(long id, string currentHash, string nextHash, DateTime utcNow,
        DateTime idleExpiresUtc, CancellationToken ct)
        => await db.Set<UserSession>()
            .Where(x => x.Id == id && x.RefreshTokenHash == currentHash && x.RevokedUtc == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.PreviousTokenHash, currentHash)
                .SetProperty(x => x.RefreshTokenHash, nextHash)
                .SetProperty(x => x.LastSeenUtc, utcNow)
                .SetProperty(x => x.IdleExpiresUtc, idleExpiresUtc), ct) == 1;

    public Task RevokeAsync(long id, string reason, DateTime utcNow, CancellationToken ct)
        => db.Set<UserSession>()
            .Where(x => x.Id == id && x.RevokedUtc == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.RevokedUtc, utcNow)
                .SetProperty(x => x.RevokeReason, reason), ct);

    public async Task<bool> StageRevokeAsync(long userId, Guid sid, string reason, DateTime utcNow, CancellationToken ct)
    {
        var session = await db.Set<UserSession>()
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Sid == sid && x.RevokedUtc == null, ct);
        if (session == null)
            return false;

        (session.RevokedUtc, session.RevokeReason) = (utcNow, reason);
        return true;
    }

    public async Task StageRevokeAllAsync(long userId, Guid? exceptSid, string reason, DateTime utcNow, CancellationToken ct)
    {
        // Every password change comes through here: with sessions off it must not depend on the session tables.
        if (!options.CurrentValue.Enabled)
            return;

        var sessions = await db.Set<UserSession>()
            .Where(x => x.UserId == userId && x.RevokedUtc == null && (exceptSid == null || x.Sid != exceptSid))
            .ToListAsync(ct);
        foreach (var session in sessions)
            (session.RevokedUtc, session.RevokeReason) = (utcNow, reason);

        db.Set<LoginTicket>().RemoveRange(await db.Set<LoginTicket>().Where(x => x.UserId == userId).ToListAsync(ct));
    }

    public void Add(LoginTicket ticket) => db.Set<LoginTicket>().Add(ticket);

    public Task<LoginTicket> FindTicketAsync(string tokenHash, DateTime utcNow, CancellationToken ct)
        => db.Set<LoginTicket>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash && x.ExpiresUtc > utcNow, ct);

    public async Task<bool> TryConsumeTicketAsync(long id, CancellationToken ct)
        => await db.Set<LoginTicket>().Where(x => x.Id == id).ExecuteDeleteAsync(ct) == 1;
}

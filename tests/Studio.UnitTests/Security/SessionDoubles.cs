using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Application.Features.Authentication.TwoFactor;
using Studio.Domain.Entities;

namespace Studio.UnitTests.Security;

/// <summary>In-memory <see cref="IUserSessionStore"/>; <c>Add</c> and <c>Stage*</c> apply at once.</summary>
internal sealed class FakeSessionStore : IUserSessionStore
{
    public List<UserSession> Sessions { get; } = [];
    public List<LoginTicket> Tickets { get; } = [];
    public List<(long UserId, Guid? Except, string Reason)> RevokedAll { get; } = [];
    public SessionUser? User { get; set; }

    /// <summary>Runs just before a rotation, to play the parallel request.</summary>
    public Action<UserSession>? BeforeRotate { get; set; }

    public Task<bool> IsValidAsync(long userId, long userRoleId, Guid sid, DateTime utcNow, CancellationToken ct)
        => Task.FromResult(Sessions.Any(x => x.Sid == sid && x.UserId == userId && x.UserRoleId == userRoleId
                                             && x.RevokedUtc == null && x.AbsoluteExpiresUtc > utcNow));

    public Task<SessionUser> FindUserAsync(long userId, CancellationToken ct)
        => Task.FromResult(User?.UserId == userId ? User : null)!;

    public void Add(UserSession session)
    {
        session.Id = Sessions.Count + 1;
        Sessions.Add(session);
    }

    public Task<UserSession> FindByRefreshKeyAsync(string refreshKeyHash, CancellationToken ct)
        => Task.FromResult(Sessions.FirstOrDefault(x => x.RefreshKeyHash == refreshKeyHash))!;

    public Task<List<UserSession>> ListActiveAsync(long userId, DateTime utcNow, CancellationToken ct)
        => Task.FromResult(Sessions.Where(x => x.UserId == userId && x.RevokedUtc == null && x.ImpersonatorUserName == null
                                               && x.IdleExpiresUtc > utcNow && x.AbsoluteExpiresUtc > utcNow).ToList());

    public Task<bool> TryRotateAsync(long id, string currentHash, string nextHash, DateTime utcNow, DateTime idleExpiresUtc,
        CancellationToken ct)
    {
        var session = Sessions.Single(x => x.Id == id);
        var race = BeforeRotate;
        BeforeRotate = null;
        race?.Invoke(session);
        if (session.RefreshTokenHash != currentHash || session.RevokedUtc != null)
            return Task.FromResult(false);

        (session.PreviousTokenHash, session.RefreshTokenHash) = (currentHash, nextHash);
        (session.LastSeenUtc, session.IdleExpiresUtc) = (utcNow, idleExpiresUtc);
        return Task.FromResult(true);
    }

    public Task RevokeAsync(long id, string reason, DateTime utcNow, CancellationToken ct)
    {
        var session = Sessions.Single(x => x.Id == id);
        (session.RevokedUtc, session.RevokeReason) = (utcNow, reason);
        return Task.CompletedTask;
    }

    public Task<bool> StageRevokeAsync(long userId, Guid sid, string reason, DateTime utcNow, CancellationToken ct)
    {
        var session = Sessions.FirstOrDefault(x => x.UserId == userId && x.Sid == sid && x.RevokedUtc == null);
        if (session != null)
            (session.RevokedUtc, session.RevokeReason) = (utcNow, reason);
        return Task.FromResult(session != null);
    }

    public Task StageRevokeAllAsync(long userId, Guid? exceptSid, string reason, DateTime utcNow, CancellationToken ct)
    {
        RevokedAll.Add((userId, exceptSid, reason));
        foreach (var session in Sessions.Where(x => x.UserId == userId && x.RevokedUtc == null && x.Sid != exceptSid))
            (session.RevokedUtc, session.RevokeReason) = (utcNow, reason);
        Tickets.RemoveAll(x => x.UserId == userId);
        return Task.CompletedTask;
    }

    public void Add(LoginTicket ticket)
    {
        ticket.Id = Tickets.Count + 1;
        Tickets.Add(ticket);
    }

    public Task<LoginTicket> FindTicketAsync(string tokenHash, DateTime utcNow, CancellationToken ct)
        => Task.FromResult(Tickets.FirstOrDefault(x => x.TokenHash == tokenHash && x.ExpiresUtc > utcNow))!;

    public Task<bool> TryConsumeTicketAsync(long id, CancellationToken ct)
        => Task.FromResult(Tickets.RemoveAll(x => x.Id == id) == 1);
}

internal static class SessionDoubles
{
    public sealed class Monitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    private sealed class Client : IClientInfoAccessor
    {
        public string IpAddress => "203.0.113.7";
        public string UserAgent => "test";
    }

    private sealed class NoTokens : ITokenIssuer
    {
        public string IssueToken(LoginUserDto user, LoginUserRoleDto role) => "token";
        public string IssueSessionToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc) => "session-token";
    }

    /// <summary>The default: two-factor switched off, so nothing behind it is touched.</summary>
    public static TwoFactorService TwoFactorOff()
        => new(null!, null!, null!, null!, Issuer(), new Monitor<TwoFactorOptions>(new TwoFactorOptions()), TimeProvider.System,
            Options.Create(new DemoOptions()));

    public static StaffSessionIssuer Issuer(bool enabled = false, IUserSessionStore? store = null,
        ITokenIssuer? tokens = null, TimeProvider? time = null)
        => new(store ?? new FakeSessionStore(), tokens ?? new NoTokens(), new Client(),
            new Monitor<AuthSessionOptions>(new AuthSessionOptions { Enabled = enabled }), time ?? TimeProvider.System);
}

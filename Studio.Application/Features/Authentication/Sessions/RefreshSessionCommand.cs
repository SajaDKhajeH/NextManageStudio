using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Authentication.Sessions;

/// <summary>
/// Trades a refresh token for a new access token and a new refresh token. Presenting a replaced token again ends the
/// session, except for the one just replaced within <see cref="AuthSessionOptions.ReuseGraceSeconds"/> (another tab).
/// </summary>
public sealed record RefreshSessionCommand(string RefreshToken) : IRequest<Result<StaffTokenDto>>;

public sealed class RefreshSessionCommandHandler(
    IUserSessionStore store,
    StaffSessionIssuer sessions,
    IOptionsMonitor<AuthSessionOptions> options,
    TimeProvider timeProvider,
    ILogger<RefreshSessionCommandHandler> logger,
    ILoginAuditLogger audit)
    : IRequestHandler<RefreshSessionCommand, Result<StaffTokenDto>>
{
    internal const string EndedMessage = "نشست شما پایان یافته است. دوباره وارد شوید.";

    public async Task<Result<StaffTokenDto>> Handle(RefreshSessionCommand request, CancellationToken ct)
    {
        if (!sessions.Enabled || !SessionSecrets.TrySplit(request.RefreshToken, out var key, out var secret))
            return Ended();

        var settings = options.CurrentValue;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var keyHash = SessionSecrets.Hash(key);
        var session = await store.FindByRefreshKeyAsync(keyHash, ct);
        if (!IsLive(session, now))
            return Ended();

        var user = await store.FindUserAsync(session.UserId, ct);
        var role = user == null ? null : LoginRoles.Offered(user.Roles, x => x.UserRoleId == session.UserRoleId)
            .FirstOrDefault(x => x.UserRoleId == session.UserRoleId);
        if (role == null)
            return Ended();

        var loginUser = new LoginUserDto
        {
            Id = user.UserId,
            UserName = user.UserName,
            FullName = user.FullName,
            Roles = [role]
        };

        var presented = SessionSecrets.Hash(secret);
        if (SessionSecrets.SameHash(presented, session.RefreshTokenHash))
        {
            var next = SessionSecrets.New();
            if (await store.TryRotateAsync(session.Id, presented, SessionSecrets.Hash(next), now,
                    now.AddMinutes(settings.IdleMinutes), ct))
                return Result<StaffTokenDto>.Ok(sessions.Tokens(loginUser, role, session, $"{key}.{next}", now));

            // A parallel request rotated (or revoked) it in between: judge the token against the new state.
            session = await store.FindByRefreshKeyAsync(keyHash, ct);
            if (!IsLive(session, now))
                return Ended();
        }

        if (SessionSecrets.SameHash(presented, session.PreviousTokenHash)
            && now - session.LastSeenUtc <= TimeSpan.FromSeconds(settings.ReuseGraceSeconds))
            return Result<StaffTokenDto>.Ok(sessions.Tokens(loginUser, role, session, refreshToken: null, now));

        logger.LogWarning("Refresh token of session {Sid} (user {UserId}) was used again; the session is revoked.",
            session.Sid, session.UserId);
        await store.RevokeAsync(session.Id, SessionRevokeReasons.TokenReuse, now, ct);
        await audit.LogEventAsync(new SecurityAuditEntry(SecurityEvents.RefreshTokenReused, user.UserId, Identifier: user.UserName));
        return Ended();
    }

    private static bool IsLive(UserSession session, DateTime now)
        => session is { RevokedUtc: null } && session.IdleExpiresUtc > now && session.AbsoluteExpiresUtc > now;

    private static Result<StaffTokenDto> Ended() => Result<StaffTokenDto>.Unauthorized(EndedMessage);
}

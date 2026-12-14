using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Authentication.Sessions;

/// <summary>Creates sessions, login tickets and the access tokens that belong to a session.</summary>
public sealed class StaffSessionIssuer(
    IUserSessionStore store,
    ITokenIssuer tokenIssuer,
    IClientInfoAccessor clientInfo,
    IOptionsMonitor<AuthSessionOptions> options,
    TimeProvider timeProvider)
{
    public bool Enabled => options.CurrentValue.Enabled;

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Tracks a new session; the caller saves.</summary>
    /// <param name="absoluteExpiresUtc">End of the session this one replaces (role switch); null for a sign-in.</param>
    public StaffTokenDto Start(LoginUserDto user, LoginUserRoleDto role, bool rememberMe, DateTime? absoluteExpiresUtc = null)
    {
        var settings = options.CurrentValue;
        var now = UtcNow;
        var key = SessionSecrets.New();
        var secret = SessionSecrets.New();
        var session = new UserSession
        {
            Sid = Guid.NewGuid(),
            UserId = user.Id,
            UserRoleId = role.UserRoleId,
            RefreshKeyHash = SessionSecrets.Hash(key),
            RefreshTokenHash = SessionSecrets.Hash(secret),
            CreatedUtc = now,
            LastSeenUtc = now,
            IdleExpiresUtc = now.AddMinutes(settings.IdleMinutes),
            AbsoluteExpiresUtc = absoluteExpiresUtc
                ?? (rememberMe ? now.AddDays(settings.RememberMeDays) : now.AddHours(settings.AbsoluteHours)),
            Ip = Truncate(clientInfo.IpAddress, UserSession.IpMaxLength),
            UserAgent = Truncate(clientInfo.UserAgent, UserSession.UserAgentMaxLength)
        };
        store.Add(session);
        return Tokens(user, role, session, $"{key}.{secret}", now);
    }

    /// <summary>A new access token for an existing session.</summary>
    public StaffTokenDto Tokens(LoginUserDto user, LoginUserRoleDto role, UserSession session, string refreshToken, DateTime now)
    {
        var expires = now.AddMinutes(options.CurrentValue.AccessTokenMinutes);
        if (expires > session.AbsoluteExpiresUtc)
            expires = DateTime.SpecifyKind(session.AbsoluteExpiresUtc, DateTimeKind.Utc);

        return new StaffTokenDto
        {
            Token = tokenIssuer.IssueSessionToken(user, role, session.Sid, expires),
            RefreshToken = refreshToken,
            RefreshExpiresInSeconds = (int)(session.AbsoluteExpiresUtc - now).TotalSeconds,
            FullName = user.FullName,
            Role = role.Name
        };
    }

    /// <summary>Tracks a single-use ticket; the caller saves.</summary>
    public string CreateTicket(long userId, bool rememberMe, bool awaitingSecondFactor = false, int? minutes = null)
    {
        var ticket = SessionSecrets.New();
        store.Add(new LoginTicket
        {
            TokenHash = SessionSecrets.Hash(ticket),
            UserId = userId,
            RememberMe = rememberMe,
            ExpiresUtc = UtcNow.AddMinutes(minutes ?? options.CurrentValue.LoginTicketMinutes),
            AwaitingSecondFactor = awaitingSecondFactor
        });
        return ticket;
    }

    private static string Truncate(string value, int maxLength)
        => string.IsNullOrEmpty(value) ? null : value.Length <= maxLength ? value : value[..maxLength];
}

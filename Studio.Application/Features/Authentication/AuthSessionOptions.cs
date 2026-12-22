using System.ComponentModel.DataAnnotations;

namespace Studio.Application.Features.Authentication;

/// <summary>Server-side staff sessions (AUTH 1), section <c>Authentication:Sessions</c>.</summary>
public sealed class AuthSessionOptions
{
    public const string SectionName = "Authentication:Sessions";

    /// <summary>
    /// Rollout switch: turn on only once the frontend that refreshes its token is deployed; an older page would be signed
    /// out when the short access token expires. While off, sign-in issues the same token as before. Once on, a staff
    /// token without a session is refused, so everyone signs in once more.
    /// </summary>
    public bool Enabled { get; init; }

    [Range(1, 60)]
    public int AccessTokenMinutes { get; init; } = 15;

    /// <summary>Signed out after this long without a refresh.</summary>
    [Range(2, 10_080)]
    public int IdleMinutes { get; init; } = 480;

    /// <summary>Longest life of a session without "remember me".</summary>
    [Range(1, 720)]
    public int AbsoluteHours { get; init; } = 12;

    [Range(1, 90)]
    public int RememberMeDays { get; init; } = 7;

    /// <summary>How long the refresh token just replaced is still answered (parallel tabs).</summary>
    [Range(0, 300)]
    public int ReuseGraceSeconds { get; init; } = 30;

    /// <summary>Time a multi-role user has to choose a role.</summary>
    [Range(1, 30)]
    public int LoginTicketMinutes { get; init; } = 5;
}

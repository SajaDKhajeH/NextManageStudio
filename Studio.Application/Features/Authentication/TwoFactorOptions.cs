using System.ComponentModel.DataAnnotations;

namespace Studio.Application.Features.Authentication;

/// <summary>Two-factor staff sign-in (AUTH 2), section <c>Authentication:TwoFactor</c>.</summary>
public sealed class TwoFactorOptions
{
    public const string SectionName = "Authentication:TwoFactor";

    /// <summary>
    /// Rollout switch, off by default. Needs <c>Authentication:Sessions:Enabled</c>. Turn on only once the
    /// <c>Login.aspx</c> with the code step is deployed. While off, nobody is asked for a code, enrolled or not.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Makes it mandatory for Admins: reminded at sign-in, forced after <see cref="AdminGraceDays"/>, and not to be
    /// turned off. Off by default: optional for everybody. An Admin whose grace period started before this was turned
    /// off gets no new one when it is turned on again.
    /// </summary>
    public bool MandatoryForAdmin { get; init; }

    /// <summary>
    /// With <see cref="MandatoryForAdmin"/>: days an Admin may keep signing in without a second factor, from the first
    /// sign-in that counts.
    /// </summary>
    [Range(0, 90)]
    public int AdminGraceDays { get; init; } = 14;

    /// <summary>How long "remember this device" skips the code.</summary>
    [Range(1, 90)]
    public int TrustedDeviceDays { get; init; } = 30;

    /// <summary>Time to enter the code (and to set the app up when that is forced at sign-in).</summary>
    [Range(2, 30)]
    public int TicketMinutes { get; init; } = 10;

    /// <summary>Codes one sign-in may try.</summary>
    [Range(1, 20)]
    public int AttemptsPerSignIn { get; init; } = 5;

    /// <summary>Wrong codes (or passwords on the security endpoints) of one user before a pause.</summary>
    [Range(2, 100)]
    public int BlockAfter { get; init; } = 10;

    [Range(1, 1440)]
    public int BlockMinutes { get; init; } = 15;

    /// <summary>Name shown in the authenticator app, before the studio's host name.</summary>
    [Required]
    public string Issuer { get; init; } = "Studio";
}

using System.ComponentModel.DataAnnotations;

namespace Studio.Application.Features.Authentication;

/// <summary>Support sign-in of a platform admin as a staff member, section <c>Authentication:Impersonation</c>.</summary>
public sealed class ImpersonationOptions
{
    public const string SectionName = "Authentication:Impersonation";

    /// <summary>Needs <c>Authentication:Sessions:Enabled</c>. Turning it off also ends running support sessions.</summary>
    public bool Enabled { get; init; } = true;

    [Range(5, 60)]
    public int SessionMinutes { get; init; } = 30;

    /// <summary>Time to open the link on the studio's domain.</summary>
    [Range(30, 600)]
    public int CodeSeconds { get; init; } = 180;

    /// <summary>
    /// When true, the platform admin must have signed in with a second factor (<c>Platform:Admins[]:TotpSecret</c>).
    /// Off by the owner's decision: the platform password alone then opens every studio.
    /// </summary>
    public bool RequirePlatformTwoFactor { get; init; }
}

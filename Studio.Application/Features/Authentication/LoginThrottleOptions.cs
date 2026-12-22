using System.ComponentModel.DataAnnotations;

namespace Studio.Application.Features.Authentication;

/// <summary>Password-guessing protection of the staff login, section <c>Authentication:LoginThrottle</c>.</summary>
public sealed class LoginThrottleOptions
{
    public const string SectionName = "Authentication:LoginThrottle";

    /// <summary>
    /// Rollout switch: turn on only once the <c>Login.aspx</c> that shows the captcha is deployed; an older page cannot
    /// sign in a user name that needs one.
    /// </summary>
    public bool Enforce { get; init; }

    /// <summary>Failed attempts after which every further one needs a captcha.</summary>
    [Range(1, 100)]
    public int CaptchaAfter { get; init; } = 5;

    /// <summary>Attempts (the later ones with a correct captcha) after which the name is paused.</summary>
    [Range(2, 1000)]
    public int BlockAfter { get; init; } = 10;

    [Range(1, 1440)]
    public int BlockMinutes { get; init; } = 15;

    /// <summary>Attempts older than this are forgotten.</summary>
    [Range(1, 720)]
    public int ForgetAfterHours { get; init; } = 24;
}

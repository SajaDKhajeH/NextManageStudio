using Studio.Application.Features.Authentication;

namespace Studio.Application.Common.Interfaces;

public enum LoginAttemptStatus
{
    /// <summary>The password may be checked.</summary>
    Granted,
    CaptchaRequired,
    Blocked
}

/// <param name="Attempts">The attempts counted including this one; 0 unless <see cref="LoginAttemptStatus.Granted"/>.</param>
public readonly record struct LoginAttempt(LoginAttemptStatus Status, int Attempts = 0);

/// <summary>Atomic per (tenant, user name) password-attempt counter.</summary>
public interface ILoginThrottleStore
{
    /// <summary>
    /// Counts the attempt <b>before</b> the password is checked, so parallel guesses cannot pass the limits. Refused
    /// attempts are not counted. The attempt that reaches <see cref="LoginThrottleOptions.BlockAfter"/> starts the block.
    /// </summary>
    Task<LoginAttempt> RegisterAttemptAsync(int tenantId, string userNameKey, bool captchaPassed,
        LoginThrottleOptions limits, DateTime utcNow, CancellationToken ct);

    /// <summary>Forgets the attempts after the password was right.</summary>
    Task ResetAsync(int tenantId, string userNameKey, CancellationToken ct);
}

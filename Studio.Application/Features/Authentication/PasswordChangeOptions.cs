namespace Studio.Application.Features.Authentication;

/// <summary>Self-service password change, section <c>Authentication:Passwords</c>.</summary>
public sealed class PasswordChangeOptions
{
    public const string SectionName = "Authentication:Passwords";

    /// <summary>
    /// Rollout switch (SEC-A08): turn on once the frontend that sends <c>currentPassword</c> is deployed. While off, a
    /// request without it is still accepted; a value that is sent is always verified.
    /// </summary>
    public bool RequireCurrentPassword { get; init; }

    /// <summary>
    /// Rollout switch (AUTH 3), off by default. Recovery then takes the new password instead of sending a temporary one,
    /// and a password someone else chose (<c>User.MustChangePassword</c>) must be replaced at sign-in. Turn on only once
    /// the <c>Login.aspx</c> with those two steps is deployed.
    /// </summary>
    public bool LifecycleEnabled { get; init; }
}

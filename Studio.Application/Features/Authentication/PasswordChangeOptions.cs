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
}

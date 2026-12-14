namespace Studio.Application.Features.Authentication;

public sealed class SecurityAuditOptions
{
    public const string SectionName = "Authentication:SecurityAudit";

    /// <summary>
    /// Rollout switch (AUTH 5), off by default: password, two-factor, session and account-pause events are written to the
    /// sign-in log. Needs the <c>SecurityAuditEvents</c> migration.
    /// </summary>
    public bool Enabled { get; init; }
}

using System.ComponentModel.DataAnnotations;

namespace Studio.Application.Features.Authentication;

public sealed class AuthCleanupOptions
{
    public const string SectionName = "Authentication:Cleanup";

    /// <summary>Rollout switch (AUTH 5), off by default. While off nothing is deleted.</summary>
    public bool Enabled { get; init; }

    /// <summary>Days a session is kept after it ended (revoked, idle or past its absolute end).</summary>
    [Range(1, 3650)]
    public int SessionDays { get; init; } = 30;

    [Range(1, 3650)]
    public int LoginTicketDays { get; init; } = 30;

    [Range(1, 3650)]
    public int TrustedDeviceDays { get; init; } = 30;

    /// <summary>Days since the last attempt. Never shorter than <c>LoginThrottle:ForgetAfterHours</c>, and never while paused.</summary>
    [Range(1, 3650)]
    public int LoginThrottleDays { get; init; } = 30;

    /// <summary>Days a row of the sign-in log is kept (sign-ins and security events, staff and customers).</summary>
    [Range(30, 3650)]
    public int AuditDays { get; init; } = 365;

    /// <summary>Rows per DELETE; kept under the lock-escalation threshold.</summary>
    [Range(1, 4000)]
    public int BatchSize { get; init; } = 1000;

    [Range(1, 168)]
    public int IntervalHours { get; init; } = 24;
}

namespace Studio.Application.Common.Interfaces;

/// <summary>
/// The only data the authentication cleanup may delete. Deliberately a closed list: the Data Protection keys, two-factor
/// secrets and backup codes are not in it.
/// </summary>
public enum AuthDataKind
{
    EndedSessions,
    ExpiredLoginTickets,
    ExpiredTrustedDevices,
    StaleLoginThrottles,
    OldAuditRows
}

public interface IAuthDataCleanupStore
{
    /// <summary>Deletes at most <paramref name="batchSize"/> rows of one tenant that ended before the cutoff.</summary>
    Task<int> DeleteBatchAsync(AuthDataKind kind, int tenantId, DateTime cutoffUtc, DateTime utcNow, int batchSize,
        CancellationToken ct);
}

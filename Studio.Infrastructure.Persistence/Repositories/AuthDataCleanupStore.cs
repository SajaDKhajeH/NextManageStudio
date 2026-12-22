using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using System.Data;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IAuthDataCleanupStore"/>
/// <remarks>Each call is one short statement in its own transaction, with an explicit <c>TenantId</c>.</remarks>
public sealed class AuthDataCleanupStore(StudioDbContext db) : IAuthDataCleanupStore
{
    public Task<int> DeleteBatchAsync(AuthDataKind kind, int tenantId, DateTime cutoffUtc, DateTime utcNow, int batchSize,
        CancellationToken ct)
        => db.Database.ExecuteSqlRawAsync(Sql(kind),
            [
                new SqlParameter("@batch", SqlDbType.Int) { Value = batchSize },
                new SqlParameter("@tenant", SqlDbType.Int) { Value = tenantId },
                new SqlParameter("@cutoff", SqlDbType.DateTime2) { Value = cutoffUtc },
                new SqlParameter("@now", SqlDbType.DateTime2) { Value = utcNow }
            ],
            ct);

    // A session ended at the first of these, so any one before the cutoff is enough; a live one has all of them ahead.
    private static string Sql(AuthDataKind kind) => kind switch
    {
        AuthDataKind.EndedSessions =>
            "DELETE TOP (@batch) FROM base.UserSession WHERE TenantId = @tenant " +
            "AND (RevokedUtc < @cutoff OR IdleExpiresUtc < @cutoff OR AbsoluteExpiresUtc < @cutoff)",
        AuthDataKind.ExpiredLoginTickets =>
            "DELETE TOP (@batch) FROM base.LoginTicket WHERE TenantId = @tenant AND ExpiresUtc < @cutoff",
        AuthDataKind.ExpiredTrustedDevices =>
            "DELETE TOP (@batch) FROM base.TrustedDevice WHERE TenantId = @tenant AND ExpiresUtc < @cutoff",
        AuthDataKind.StaleLoginThrottles =>
            "DELETE TOP (@batch) FROM base.LoginThrottle WHERE TenantId = @tenant AND LastAttemptUtc < @cutoff " +
            "AND (BlockedUntilUtc IS NULL OR BlockedUntilUtc <= @now)",
        AuthDataKind.OldAuditRows =>
            "DELETE TOP (@batch) FROM base.LoginAuditLog WHERE TenantId = @tenant AND OccurredAtUtc < @cutoff",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
}

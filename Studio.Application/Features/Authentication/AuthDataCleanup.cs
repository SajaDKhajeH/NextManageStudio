using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Authentication;

/// <summary>Removes the expired authentication data of one tenant, batch by batch (AUTH 5, LAL-05).</summary>
public sealed class AuthDataCleanup(
    IAuthDataCleanupStore store,
    IOptionsMonitor<AuthCleanupOptions> options,
    IOptions<LoginThrottleOptions> throttle)
{
    /// <returns>Deleted rows per kind; empty while the switch is off.</returns>
    public async Task<Dictionary<AuthDataKind, int>> RunAsync(int tenantId, DateTime utcNow, CancellationToken ct)
    {
        var settings = options.CurrentValue;
        var deleted = new Dictionary<AuthDataKind, int>();

        foreach (var kind in Enum.GetValues<AuthDataKind>())
        {
            // Read again for every batch, so switching the job off stops it.
            var cutoff = Cutoff(kind, settings, throttle.Value, utcNow);
            int batch;
            do
            {
                if (!options.CurrentValue.Enabled)
                    return deleted;

                ct.ThrowIfCancellationRequested();
                batch = await store.DeleteBatchAsync(kind, tenantId, cutoff, utcNow, settings.BatchSize, ct);
                deleted[kind] = deleted.GetValueOrDefault(kind) + batch;
            } while (batch >= settings.BatchSize);
        }

        return deleted;
    }

    internal static DateTime Cutoff(AuthDataKind kind, AuthCleanupOptions settings, LoginThrottleOptions limits, DateTime utcNow)
        => kind switch
        {
            AuthDataKind.EndedSessions => utcNow.AddDays(-settings.SessionDays),
            AuthDataKind.ExpiredLoginTickets => utcNow.AddDays(-settings.LoginTicketDays),
            AuthDataKind.ExpiredTrustedDevices => utcNow.AddDays(-settings.TrustedDeviceDays),
            // Deleting a counter forgets the attempts, so never sooner than the throttle itself would.
            AuthDataKind.StaleLoginThrottles => utcNow - TimeSpan.FromHours(
                Math.Max(settings.LoginThrottleDays * 24, limits.ForgetAfterHours)),
            AuthDataKind.OldAuditRows => utcNow.AddDays(-settings.AuditDays),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
}

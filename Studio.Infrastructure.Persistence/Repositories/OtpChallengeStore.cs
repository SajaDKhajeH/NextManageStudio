using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IOtpChallengeStore"/>
/// <remarks>
/// Uses set-based <c>ExecuteUpdateAsync</c> (one UPDATE … WHERE per call); it bypasses the change tracker and the
/// save interceptors, so every predicate carries an explicit <c>TenantId</c>.
/// </remarks>
public sealed class OtpChallengeStore(StudioDbContext db) : IOtpChallengeStore
{
    public async Task<bool> TryRegisterAttemptAsync(int tenantId, long notificationId, int maxAttempts, CancellationToken ct)
    {
        var updated = await db.Set<Notification>()
            .Where(x => x.Id == notificationId
                        && x.TenantId == tenantId
                        && x.OTPCode != null
                        && !x.Canceled
                        && x.OTPVerifyAttempts < maxAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.OTPVerifyAttempts, x => x.OTPVerifyAttempts + 1), ct);

        return updated == 1;
    }

    public async Task<bool> TryConsumeAsync(int tenantId, long notificationId, long consumedById, DateTime consumedAt, CancellationToken ct)
    {
        var updated = await db.Set<Notification>()
            .Where(x => x.Id == notificationId
                        && x.TenantId == tenantId
                        && x.OTPCode != null
                        && !x.Canceled)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Canceled, true)
                .SetProperty(x => x.CanceledById, consumedById)
                .SetProperty(x => x.CanceledTime, consumedAt), ct);

        return updated == 1;
    }
}

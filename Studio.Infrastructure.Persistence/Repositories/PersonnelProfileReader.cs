using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.PersonnelProfile;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Repositories;

public sealed class PersonnelProfileReader(StudioDbContext db) : IPersonnelProfileReader
{
    public Task<List<Alert>> GetOwnedAlertsAsync(long userId, bool includeFinance, bool ownOnly, CancellationToken ct)
        => db.Set<Alert>().AsNoTracking()
            .Where(a => (a.OwnerUserId == userId || a.OwnerUserIds.Contains("," + userId + ",")) && a.Status != AlertStatus.Cancelled
                        && (includeFinance || a.Category != AlertCategory.Finance)
                        && (!ownOnly || db.Set<AlertRule>().Any(r => r.Id == a.RuleId && (r.Recipients & AlertRecipients.Owner) != 0)))
            .OrderByDescending(a => a.CreatedAtUtc).ThenByDescending(a => a.Id)
            .ToListAsync(ct);
}

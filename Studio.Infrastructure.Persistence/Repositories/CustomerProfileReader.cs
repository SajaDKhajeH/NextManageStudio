using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.CustomerProfile;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Repositories;

public sealed class CustomerProfileReader(StudioDbContext db) : ICustomerProfileReader
{
    public Task<List<Alert>> GetAlertsAsync(long familyId, bool includeFinance, CancellationToken ct)
        => db.Set<Alert>().AsNoTracking()
            .Where(a => a.FamilyId == familyId && (includeFinance || a.Category != AlertCategory.Finance))
            .OrderByDescending(a => a.CreatedAtUtc).ThenByDescending(a => a.Id)
            .ToListAsync(ct);

    public async Task<Dictionary<(long ProjectId, ProductionTransitionKind Kind), DateTime>> GetStageEntriesAsync(
        IReadOnlyCollection<long> projectIds, CancellationToken ct)
    {
        var rows = await db.Set<ProductionTransition>().AsNoTracking()
            .Where(t => projectIds.Contains(t.ProjectId))
            .GroupBy(t => new { t.ProjectId, t.Kind })
            .Select(g => new { g.Key.ProjectId, g.Key.Kind, At = g.Max(t => t.EnteredAtUtc) })
            .ToListAsync(ct);
        return rows.ToDictionary(x => (x.ProjectId, x.Kind), x => x.At);
    }
}

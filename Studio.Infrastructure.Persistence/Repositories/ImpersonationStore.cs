using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IImpersonationStore"/>
public sealed class ImpersonationStore(StudioDbContext db) : IImpersonationStore
{
    public void Add(ImpersonationGrant grant) => db.Set<ImpersonationGrant>().Add(grant);

    public Task<ImpersonationGrant> FindByCodeHashAsync(string codeHash, CancellationToken ct)
        => db.Set<ImpersonationGrant>().AsNoTracking().FirstOrDefaultAsync(x => x.CodeHash == codeHash, ct);

    public async Task<bool> TryConsumeAsync(long id, Guid sid, DateTime utcNow, CancellationToken ct)
        => await db.Set<ImpersonationGrant>()
            .Where(x => x.Id == id && x.ConsumedUtc == null && x.CodeExpiresUtc > utcNow)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.ConsumedUtc, utcNow)
                .SetProperty(x => x.Sid, sid), ct) == 1;

    public async Task StageEndAsync(Guid sid, DateTime utcNow, CancellationToken ct)
    {
        var grant = await db.Set<ImpersonationGrant>().FirstOrDefaultAsync(x => x.Sid == sid && x.EndedUtc == null, ct);
        if (grant != null)
            grant.EndedUtc = utcNow;
    }
}

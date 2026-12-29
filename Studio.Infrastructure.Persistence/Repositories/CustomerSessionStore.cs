using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="ICustomerSessionStore"/>
/// <remarks>Every query goes through the tenant filters of the context.</remarks>
public sealed class CustomerSessionStore(StudioDbContext db) : ICustomerSessionStore
{
    public async Task StartAsync(CustomerSession session, CancellationToken ct)
    {
        await db.Set<CustomerSession>()
            .Where(x => x.PersonId == session.PersonId && (x.RevokedUtc != null || x.ExpiresUtc <= session.CreatedUtc))
            .ExecuteDeleteAsync(ct);
        db.Set<CustomerSession>().Add(session);
        await db.SaveChangesAsync(ct);
    }

    public Task<bool> IsValidAsync(long personId, Guid sid, DateTime utcNow, CancellationToken ct)
        => db.Set<CustomerSession>().AsNoTracking().AnyAsync(s =>
            s.Sid == sid && s.PersonId == personId && s.RevokedUtc == null && s.ExpiresUtc > utcNow
            && db.Set<Family>().Any(f => (f.FatherId == personId && f.Father.Mobile == s.Mobile)
                                         || (f.MotherId == personId && f.Mother.Mobile == s.Mobile)), ct);

    public Task RevokeAsync(long personId, Guid sid, DateTime utcNow, CancellationToken ct)
        => db.Set<CustomerSession>()
            .Where(x => x.Sid == sid && x.PersonId == personId && x.RevokedUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedUtc, utcNow), ct);
}

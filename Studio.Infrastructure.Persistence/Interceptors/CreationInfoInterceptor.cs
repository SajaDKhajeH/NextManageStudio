using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Common;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Interceptors;

public class CreationInfoInterceptor(ICurrentUserService currentUserService) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct)
    {
        var context = eventData.Context;
        if (context == null)
            return base.SavingChangesAsync(eventData, result, ct);

        // PERSIST-03: creation info is stamped on INSERT only. Modified rows whose CreatedById had been zeroed
        // (e.g. by a blind SetValues) used to get "now / current editor" as their creation info.
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Added && entry.Entity is CreateableEntity entity && entity.CreatedById == 0)
            {
                entity.CreationTime = DateTime.Now;
                if (entity.CreatedById == 0)
                    entity.CreatedById = currentUserService.UserId;
                if (entity.CreatedById == 0)
                    entity.CreatedById = SeedConstants.AdminId;
            }
        }
        return base.SavingChangesAsync(eventData, result, ct);
    }
}

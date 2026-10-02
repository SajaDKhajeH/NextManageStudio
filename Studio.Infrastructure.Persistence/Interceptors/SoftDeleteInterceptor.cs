using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Common;

namespace Studio.Infrastructure.Persistence.Interceptors;

public class SoftDeleteInterceptor(ICurrentUserService currentUserService) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct)
    {
        var context = eventData.Context;
        if (context == null) return base.SavingChangesAsync(eventData, result, ct);

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is BaseEntity entity && entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entity.Deleted = true;
                if (currentUserService.UserId > 0)
                    entity.DeletedById = currentUserService.UserId;
                entity.DeletedTime = DateTime.Now;
            }
        }

        return base.SavingChangesAsync(eventData, result, ct);
    }
}

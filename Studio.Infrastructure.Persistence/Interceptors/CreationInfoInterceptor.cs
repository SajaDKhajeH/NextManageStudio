using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Common;
using Studio.Domain.Entities.Projects;

namespace Studio.Infrastructure.Persistence.Interceptors;

public class CreationInfoInterceptor(ICurrentUserService currentUserService) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;
        if (context == null)
            return base.SavingChangesAsync(eventData, result, cancellationToken);

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is BaseEntity entity && entry.State == EntityState.Added)
            {
                entity.CreationTime = DateTime.UtcNow;
                if (entity.CreatedById == Guid.Empty)
                    entity.CreatedById = currentUserService.UserId;
                if (entity.CreatedById == Guid.Empty)
                    throw new InvalidOperationException("entity.CreatedById == Guid.Empty");
            }
            else if (entry.Entity is ProjectLog projectLog /*&& entry.State == EntityState.Added always is add*/)
            {
                projectLog.CreationTime = DateTime.UtcNow;
                projectLog.CreatedById = currentUserService.UserId;
            }
        }
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}

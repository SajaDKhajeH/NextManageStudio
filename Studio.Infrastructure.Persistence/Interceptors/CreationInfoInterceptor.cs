using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Common;

namespace Studio.Infrastructure.Persistence.Interceptors
{
    public class CreationInfoInterceptor(ICurrentUserService currentUserService) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var context = eventData.Context;
            if (context == null) return base.SavingChangesAsync(eventData, result, cancellationToken);

            foreach (var entry in context.ChangeTracker.Entries())
            {
                if (entry.Entity is BaseEntity entity && entry.State == EntityState.Added)
                {
                    entity.CreationTime = DateTime.UtcNow;
                    entity.CreatedById = currentUserService.UserId; 
                }
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

}

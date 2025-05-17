using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Studio.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Studio.Application.Common.Interfaces;

namespace Studio.Infrastructure.Persistence.Interceptors
{
    public class ModifyInfoInterceptor(ICurrentUserService currentUserService) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var context = eventData.Context;
            if (context == null) return base.SavingChangesAsync(eventData, result, cancellationToken);

            foreach (var entry in context.ChangeTracker.Entries())
            {
                if (entry.Entity is BaseEntity entity && entry.State == EntityState.Modified)
                {
                    entity.ModifiedTime = DateTime.UtcNow;
                    entity.ModifiedById = currentUserService.UserId;
                }
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

}

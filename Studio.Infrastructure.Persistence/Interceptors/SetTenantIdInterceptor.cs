using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Studio.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Studio.Application.Common.Interfaces;

namespace Studio.Infrastructure.Persistence.Interceptors;

public class SetTenantIdInterceptor(ITenantService tenantService) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;
        if (context == null) return base.SavingChangesAsync(eventData, result, cancellationToken);

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is BaseEntity entity && entry.State == EntityState.Added)
            {
                entity.TenantId = tenantService.CurrentTenant.TenantId;
            }
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Common;

namespace Studio.Infrastructure.Persistence.Interceptors;

public class SetTenantIdInterceptor(ICurrentTenantService tenantService) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken)
    {
        var context = eventData.Context;
        if (context == null) return base.SavingChangesAsync(eventData, result, cancellationToken);

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is BaseTenantEntity entity && entry.State == EntityState.Added)
            {
                if (entity.TenantId == 0)
                    entity.TenantId = tenantService.CurrentTenant.TenantId;
            }
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}

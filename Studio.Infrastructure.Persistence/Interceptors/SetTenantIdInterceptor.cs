using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Common;
using Studio.Domain.Entities.Projects;

namespace Studio.Infrastructure.Persistence.Interceptors;

public class SetTenantIdInterceptor(ICurrentTenantService tenantService) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;
        if (context == null) return base.SavingChangesAsync(eventData, result, cancellationToken);

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is BaseEntity entity && entry.State == EntityState.Added)
            {
                if (entity.TenantId == 0)
                    entity.TenantId = tenantService.CurrentTenant.TenantId;
            }
            else if (entry.Entity is ProjectLog projectLog /*&& entry.State == EntityState.Added always is add*/)
            {
                if (projectLog.TenantId == 0)
                    projectLog.TenantId = tenantService.CurrentTenant.TenantId;
            }
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}

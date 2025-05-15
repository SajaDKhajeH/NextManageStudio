using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Invoices;

namespace Studio.Infrastructure.Persistence.Interceptors
{
    public class InvoiceNumberInterceptor(ITenantService tenantService) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var context = eventData.Context;
            if (context == null)
                return await base.SavingChangesAsync(eventData, result, cancellationToken);

            foreach (var entry in context.ChangeTracker.Entries())
            {
                if (entry.Entity is Invoice entity && entry.State == EntityState.Added)
                {
                    var invoiceCount = await context.Set<Invoice>()
                            .CountAsync(i => i.TenantId == tenantService.CurrentTenant.TenantId, cancellationToken);
                    entity.InvoiceNumber = invoiceCount + 1;
                }
            }

            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

}

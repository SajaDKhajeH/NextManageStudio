using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Invoices;

namespace Studio.Infrastructure.Persistence.Interceptors;

public class InvoiceNumberInterceptor(ICurrentTenantService tenantService) : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken)
    {
        var context = eventData.Context;
        if (context == null)
            return await base.SavingChangesAsync(eventData, result, cancellationToken);

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is Invoice entity && entry.State == EntityState.Added)
            {
                int invoiceNumber = 1;
                var tenantId = tenantService.CurrentTenant.TenantId;
                if (await context.Set<Invoice>().AnyAsync(i => i.TenantId == tenantId, cancellationToken))
                {
                    invoiceNumber = await context.Set<Invoice>()
                            .Where(i => i.TenantId == tenantId)
                            .MaxAsync(i => i.InvoiceNumber, cancellationToken);
                    invoiceNumber++;
                }
                entity.InvoiceNumber = invoiceNumber;
            }
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}

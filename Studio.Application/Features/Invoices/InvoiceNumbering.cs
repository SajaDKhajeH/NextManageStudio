using Studio.Domain.Entities.Invoices;

namespace Studio.Application.Features.Invoices;

/// <summary>
/// Issues the next invoice number of a tenant (PERSIST-02; was InvoiceNumberInterceptor). Runs inside the caller's
/// transaction under a per-tenant application lock, counts soft-deleted invoices too (their numbers are never
/// reissued), and the unique index <c>UX_Invoice_TenantId_InvoiceNumber</c> is the database backstop.
/// </summary>
internal static class InvoiceNumbering
{
    public static async Task AssignAsync(IStudioUnitOfWork uow, Invoice invoice, int tenantId, CancellationToken ct)
    {
        await uow.AcquireExclusiveLockAsync($"invoice-number:{tenantId}", ct);

        var max = await uow.Invoices
            .IgnoreQueryFilters()
            .Where(i => i.TenantId == tenantId)
            .MaxAsync(i => (int?)i.InvoiceNumber, ct) ?? 0;

        invoice.InvoiceNumber = max + 1;
    }
}

namespace Studio.Domain.Entities.Invoices;

public class InvoiceChange : BaseTenantEntity // DOM-01: TenantId backfilled from the invoice
{
    public long InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public string ChangeText { get; set; }
}

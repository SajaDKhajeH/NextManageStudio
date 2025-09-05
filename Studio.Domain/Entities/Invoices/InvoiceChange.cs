namespace Studio.Domain.Entities.Invoices;

public class InvoiceChange
{
    public long Id { get; set; }
    public long InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public string ChangeText { get; set; }
    public DateTime CreationTime { get; set; }
    public long CreatedById { get; set; }
}

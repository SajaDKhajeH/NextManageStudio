namespace Studio.Domain.Entities.Invoices;

public class InvoiceChange
{
    public long Id { get; set; }
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public string ChangeText { get; set; }
    public DateTime CreationTime { get; set; }
    public Guid CreatedById { get; set; }
}

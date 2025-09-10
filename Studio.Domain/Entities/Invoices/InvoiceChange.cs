namespace Studio.Domain.Entities.Invoices;

public class InvoiceChange : CreateableEntity
{
    public long InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public string ChangeText { get; set; }
}

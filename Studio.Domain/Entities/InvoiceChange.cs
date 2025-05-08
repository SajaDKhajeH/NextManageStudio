namespace Studio.Domain.Entities;

public class InvoiceChange 
{
    public Guid Id { get; set; }
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public string ChangeText { get; set; }
    public DateTime CreationTime { get; set; }
    public long CreatedBy { get; set; }
}

namespace Studio.Domain.Entities.Invoices;

public class InvoiceDetail : BaseEntity<long>
{
    public long InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public long ProductId { get; set; }
    public Product Product { get; set; }
    public decimal Price { get; set; }
    public int Count { get; set; }
    public decimal SumPrice { get; set; }
    public string Description { get; set; }
    public decimal BuyPrice { get; set; }
}

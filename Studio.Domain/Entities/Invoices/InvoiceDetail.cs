namespace Studio.Domain.Entities.Invoices;

public class InvoiceDetail : BaseEntity<Guid>
{
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; }
    public decimal Price { get; set; }
    public int Count { get; set; }
    public decimal SumPrice { get; set; }
    public string Description { get; set; }
    public decimal BuyPrice { get; set; }
    public short ShotCount { get; set; }
    public bool IsGift { get; set; }
}

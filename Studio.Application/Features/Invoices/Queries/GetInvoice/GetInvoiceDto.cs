namespace Studio.Application.Features.Invoices.Queries.GetInvoice;

public class GetInvoiceDto
{
    public int InvoiceNumber { get; set; }
    public Guid FamilyId { get; set; }
    public string Date { get; set; }
    public string Desc { get; set; }
    public decimal DiscountPercent { get; set; }
    public List<GetInvoiceDetailDto> InvoiceDetails { get; set; }
}
public class GetInvoiceDetailDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductTitle { get; set; }
    public string ProductGroupTitle { get; set; }
    public string Desc { get; set; }
    public decimal Price { get; set; }
    public int Count { get; set; }
}
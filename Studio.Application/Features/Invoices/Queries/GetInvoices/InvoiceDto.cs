namespace Studio.Application.Features.Invoices.Queries;

public class InvoiceDto
{
    public long Id { get; set; }
    public Guid Guid { get; set; }
    public int InvoiceNumber { get; set; }
    public long FamilyId { get; set; }
    public string FamilyTitle { get; set; }
    public string Date { get; set; }
    public decimal SumPrice { get; set; }
    public decimal SumDiscount { get; set; }
    public decimal FinalPrice { get; set; }
    public int StatusPriority { get; set; }
    public string FinanStatus { get; set; }
    public decimal DebitPrice { get; set; }
}

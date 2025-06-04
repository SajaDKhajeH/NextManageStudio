namespace Studio.Application.Features.Invoices.Queries;

public class InvoiceDto
{
    public Guid Id { get; set; }
    public int InvoiceNumber { get; set; }
    public Guid FamilyId { get; set; }
    public string FamilyTitle { get; set; }
    public string Date { get; set; }
    public decimal SumPrice { get; set; }
    public decimal SumDiscount { get; set; }
    public string StatusTitle { get; set; }
    public string Photographer { get; set; }
    public string Designer { get; set; }
    public int StatusPriority { get; set; }
    public string FinanStatus { get; set; }
}

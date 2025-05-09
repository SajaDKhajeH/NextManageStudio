namespace Studio.Application.Features.Invoices.Queries;

public class InvoiceDto
{
    public Guid FactorId { get; set; }
    public string FamilyTitle { get; set; }
    public string FactorDate { get; set; }
    public decimal ModPrice { get; set; }
    public bool ForceDesign { get; set; }
    public Guid? DesignerId { get; set; }
    public string DesignerName { get; set; }
    public string StatusTitle { get; set; }
    public int StatusPriority { get; set; }
}

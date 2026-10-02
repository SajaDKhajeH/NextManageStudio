namespace Studio.Application.Features.Families.Queries.GetFamilyFinancialInfoForTrackingModal;

public class FamilyFinancialInfoForTrackingDto
{
    public string InvoiceCount { get; set; }
    public string TotalInvoices { get; set; }
    public string TotalDiscount { get; set; }
    public string TotalGift { get; set; }
    public string TotalPayment { get; set; }
    public string RemainingBalance { get; set; }
    public string FinancialStatus { get; set; }
}

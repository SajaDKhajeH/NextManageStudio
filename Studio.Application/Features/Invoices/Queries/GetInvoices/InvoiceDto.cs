namespace Studio.Application.Features.Invoices.Queries;

public class InvoiceDto
{
    public long Id { get; set; }
    public Guid Guid { get; set; }
    public int InvoiceNumber { get; set; }
    public long? ProjectId { get; set; }
    public long FamilyId { get; set; }
    public string FamilyTitle { get; set; }
    public bool CanViewCustomerProfile { get; set; }
    public string Date { get; set; }
    public decimal SumPrice { get; set; }
    public decimal SumDiscount { get; set; }
    public decimal FinalPrice { get; set; }
    public int StatusPriority { get; set; }
    public string FinanStatus { get; set; }
    public decimal DebitPrice { get; set; }
    /// <summary>مانده بدهی همین فاکتور (قابل پرداخت − مبالغ تخصیص‌یافته)؛ هیچ‌گاه منفی نیست.</summary>
    public decimal InvoiceBalance { get; set; }
    /// <summary>مانده بدهی پروژه‌ی فاکتور (فاکتورهای باز منهای پیش‌پرداخت)؛ بدون پروژه = مانده فاکتورهای بدون پروژه مشتری.</summary>
    public decimal ProjectBalance { get; set; }
    /// <summary>مانده بدهی کل مشتری؛ هیچ‌گاه منفی نیست.</summary>
    public decimal TotalBalance { get; set; }
}

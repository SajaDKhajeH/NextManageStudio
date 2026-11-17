namespace Studio.Application.Features.Invoices.Queries.GetForPrint;

/// <summary>
/// Printable invoice for the customer link <c>r.aspx?invoice={Guid}</c> (SMS on invoice create/update) and the staff
/// print buttons (FE-HIGH-07). Anonymous: the unguessable invoice <c>Guid</c> is the access key.
/// </summary>
public class GetInvoiceForPrintDto
{
    public int InvoiceNumber { get; set; }
    /// <summary>Shamsi invoice date.</summary>
    public string InvoiceDate { get; set; }
    public string FatherFirstName { get; set; }
    public string FatherLastName { get; set; }
    public string FatherMobile { get; set; }
    public string MotherFirstName { get; set; }
    public string MotherLastName { get; set; }
    public string MotherMobile { get; set; }
    public string ProjectTypeTitle { get; set; }
    public decimal SumPrice { get; set; }
    public decimal DiscountPrice { get; set; }
    public decimal TaxPrice { get; set; }
    public byte TaxPercent { get; set; }
    /// <summary>SumPrice + TaxPrice − DiscountPrice (same rule as <c>Invoice.FinalPrice</c>).</summary>
    public decimal FinalPrice { get; set; }
    /// <summary>The tenant's money unit label (تومان / ریال) — the print page must not hard-code it.</summary>
    public string CurrencyTitle { get; set; }
    public string FamilyTitle { get; set; }
    public string FamilyTel { get; set; }
    public string FamilyAddress { get; set; }
    /// <summary>Project contract date (Shamsi), when the invoice belongs to a project.</summary>
    public string Date { get; set; }
    public string ProjectStartDate { get; set; }
    public List<InvoiceDetailForPrint> Details { get; set; }
    public class InvoiceDetailForPrint
    {
        public string Desc { get; set; }
        public int Count { get; set; }
        public decimal Fee { get; set; }
        public decimal Sum { get; set; }
    }
}

namespace Studio.Application.Features.Invoices.Queries.GetForPrint;

public class GetInvoiceForPrintDto
{
    public decimal SumPrice { get; set; }
    public decimal DiscountPrice { get; set; }
    public decimal FinalPrice { get; set; }
    public string FamilyTitle { get; set; }
    public string FamilyTel { get; set; }
    public string FamilyAddress { get; set; }
    public string Date { get; set; }
    public List<InvoiceDetailForPrint> Details { get; set; }
    public class InvoiceDetailForPrint
    {
        public string Desc { get; set; }
        public int Count { get; set; }
        public decimal Fee { get; set; }
        public decimal Sum { get; set; }
    }
}

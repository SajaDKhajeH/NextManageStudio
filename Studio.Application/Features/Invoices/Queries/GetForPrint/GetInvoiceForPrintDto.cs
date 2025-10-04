namespace Studio.Application.Features.Invoices.Queries.GetForPrint;

public class GetInvoiceForPrintDto
{
    public string FatherFirstName { get; set; }
    public string FatherLastName { get; set; }
    public string FatherMobile { get; set; }
    public string MotherFirstName { get; set; }
    public string MotherLastName { get; set; }
    public string MotherMobile { get; set; }
    public string ProjectStartDate { get; set; }
    public string ProjectTypeTitle { get; set; }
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

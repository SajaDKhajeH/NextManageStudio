using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities.Invoices;

public class Invoice : BaseEntity<long>
{
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public int InvoiceNumber { get; set; }
    public string Date { get; set; }
    public DateTime DateMiladi { get; set; }
    public decimal SumPrice { get; set; }
    public decimal SumDiscount { get; set; }
    public decimal FinalPrice
    {
        get
        {
            return SumPrice + TaxPrice - SumDiscount;
        }
    }
    public decimal TaxPrice { get; set; }
    public byte TaxPercent { get; set; }
    public decimal PaidPrice { get; set; }
    public byte DetailCount { get; set; }
    public decimal DiscountPercent { get; set; }
    public string Description { get; set; }
    public bool IsArchive { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public ICollection<InvoiceDetail> InvoiceDetails { get; set; }
    public ICollection<InvoiceChange> InvoiceChanges { get; set; }
}

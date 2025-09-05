using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities;

public class Pay : BaseEntity<long>
{
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public long? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public decimal BedPrice { get; set; }
    public decimal BesPrice { get; set; }
    public string Date { get; set; }
    public DateTime MiladiDate { get; set; }
    public long PayTypeId { get; set; }
    public Item PayType { get; set; }
    public long? CashBankId { get; set; }
    public Item CashBank { get; set; }
    public User CreatedBy { get; set; }
    public string TrackingCode { get; set; }
    public string Description { get; set; }
}

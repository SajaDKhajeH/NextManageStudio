using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities;

public class Pay : BaseEntity<Guid>
{
    public Guid FamilyId { get; set; }
    public Family Family { get; set; }
    public Guid? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public Guid? ProjectId { get; set; }
    public Project Project { get; set; }
    public decimal BedPrice { get; set; }
    public decimal BesPrice { get; set; }
    public string Date { get; set; }
    public DateTime MiladiDate { get; set; }
    public Guid PayTypeId { get; set; }
    public Item PayType { get; set; }
    public Guid? CashBankId { get; set; }
    public Item CashBank { get; set; }
    public User CreatedBy { get; set; }
    public string TrackingCode { get; set; }
    public string Description { get; set; }
}

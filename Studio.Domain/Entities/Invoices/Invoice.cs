using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities.Invoices;

public class Invoice : BaseEntity<Guid>
{
    public Guid FamilyId { get; set; }
    public Family Family { get; set; }
    public int InvoiceStatusId { get; set; } 
    public InvoiceStatus InvoiceStatus { get; set; }
    public int InvoiceNumber { get; set; }
    public string Date { get; set; }
    public DateTime DateMiladi { get; set; }
    public decimal SumPrice { get; set; }
    public decimal SumDiscount { get; set; }
    public decimal TaxPrice { get; set; }
    public byte TaxPercent { get; set; }
    public decimal PaidPrice { get; set; }
    public byte DetailCount { get; set; }
    public decimal DiscountPercent { get; set; }
    public string Description { get; set; }
    public bool IsForceDesign { get; set; }
    public Guid? TypePhotographyId { get; set; }
    public Item TypePhotography { get; set; }
    public Guid? PhotographerId { get; set; }
    public User Photographer { get; set; }
    public Guid? DesignerId { get; set; }
    public User Designer { get; set; }
    public bool IsGift { get; set; }
    public bool IsArchive { get; set; }
    public bool Delivered { get; set; }
    public bool NeedEditedPictures { get; set; }
    public Guid? ProjectId { get; set; }
    public Project Project { get; set; }
    public ICollection<InvoiceDetail> InvoiceDetails { get; set; }
    public ICollection<InvoiceChange> InvoiceChanges { get; set; }
}

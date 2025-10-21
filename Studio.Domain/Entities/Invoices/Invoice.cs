using Studio.Domain.Entities.Projects;
using Studio.Domain.Events;

namespace Studio.Domain.Entities.Invoices;

public class Invoice : BaseEntity
{
    public Guid Guid { get; set; }
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public int InvoiceNumber { get; set; }
    public string Date { get; set; }
    public DateTime DateMiladi { get; set; }
    /// <summary>
    /// this is not payable invoice price and must inc Tax Price and - SumDiscount
    /// </summary>
    public decimal SumPrice { get; set; }
    public decimal SumDiscount { get; set; }
    /// <summary>
    /// this is payable invoice price without - SumDiscount
    /// </summary>
    public decimal SumPriceWithTax
    {
        get
        {
            return SumPrice + TaxPrice;
        }
    }
    public decimal FinalPrice
    {
        get
        {
            return SumPrice + TaxPrice - SumDiscount;
        }
    }
    public decimal TaxPrice { get; set; }
    public byte TaxPercent { get; set; }
    public byte DetailCount { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal DiscountPrice { get; set; }
    public string Description { get; set; }
    public bool IsArchive { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public virtual ICollection<Transaction> Payments { get; set; }
    public virtual ICollection<InvoiceDetail> InvoiceDetails { get; set; }
    public virtual ICollection<InvoiceChange> InvoiceChanges { get; set; }
    
    
    
    
    private readonly List<IDomainEvent> _domainEvents = new List<IDomainEvent>();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void AddDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void RemoveDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Remove(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}

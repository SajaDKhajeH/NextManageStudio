using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Tags;
using Studio.Domain.Events;

namespace Studio.Domain.Entities;

public class Family : BaseEntity
{
    public Family()
    {
        Guid = Guid.NewGuid();
    }
    public Guid Guid { get; set; }
    public long? FatherId { get; set; }
    public Person Father { get; set; }
    public long? MotherId { get; set; }
    public Person Mother { get; set; }
    public long? DiscoveryMethodId { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public string MarriageDate { get; set; }
    public DateTime? MarriageDateMiladi { get; set; }
    public string Address { get; set; }
    public string Tel { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool RequireSettlementForMediaApproval { get; set; }

    public virtual ICollection<Invoice> Invoices { get; set; }
    public virtual ICollection<Child> Children { get; set; }
    public virtual ICollection<Transaction> Transactions { get; set; }
    public virtual ICollection<FamilyTag> FamilyTags { get; set; }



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

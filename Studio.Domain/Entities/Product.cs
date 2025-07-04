using Studio.Domain.Events;

namespace Studio.Domain.Entities;

public class Product : BaseEntity<Guid>
{
    public string Title { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
    public decimal? SalePrice { get; set; }
    public decimal? BuyPriceInitialInventory { get; set; }
    public int? InitialInventoryCount { get; set; }
    public int GroupId { get; set; }
    public ProductGroup Group { get; set; }
    public string Description { get; set; } = string.Empty;
    public int Priority { get; set; }
    public bool CheckInventory { get; set; } = false;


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

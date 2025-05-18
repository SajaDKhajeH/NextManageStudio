namespace Studio.Domain.Entities;

public class Tenant
{
    public int Id { get; set; }
    public string ApiKey { get; set; }
    public string FullName { get; set; }
    public string Mobile { get; set; }
    public string WebsiteUrl { get; set; }
    public string DomainName { get; set; }
    public string BusinessName { get; set; }
    public DateTime CreationTime { get; set; }
    public bool Active { get; set; }


    private readonly List<object> _domainEvents = new List<object>();
    public IReadOnlyCollection<object> DomainEvents => _domainEvents;

    public void AddDomainEvent(object domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
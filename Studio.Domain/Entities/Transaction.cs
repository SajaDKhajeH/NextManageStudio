using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Events;

namespace Studio.Domain.Entities;

public class Transaction : BaseEntity
{
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public long? ScheduleId { get; set; }
    public Schedule Schedule { get; set; }
    public long? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public decimal BedPrice { get; set; }
    public decimal BesPrice { get; set; }
    public string PriceUnit { get; set; }
    public string Date { get; set; }
    public DateTime MiladiDate { get; set; }
    /// <summary>
    /// نحوه پرداخت
    /// </summary>
    public long? PayTypeId { get; set; }
    /// <summary>
    /// نحوه پرداخت
    /// </summary>
    public Item PayType { get; set; }
    /// <summary>
    /// بابت
    /// </summary>
    public PayRegards PayRegard { get; set; }
    public long? CashBankId { get; set; }
    public Item CashBank { get; set; }
    public string TrackingCode { get; set; }
    public string Description { get; set; }
    public long? OnlinePaymentId { get; set; }

    private readonly List<IDomainEvent> _domainEvents = new ();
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

using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Events;

namespace Studio.Domain.Entities;

public class Schedule : BaseEntity<Guid>
{
    public Guid FamilyId { get; set; }
    public Family Family { get; set; }
    public Guid? ProjectId { get; set; }
    public Project Project { get; set; }
    public string Date { get; set; }
    public DateTime MiladiDate { get; set; }
    public TimeSpan Time { get; set; }
    public Guid? SchedulerId { get; set; }
    public User Scheduler { get; set; }
    public Guid? PhotographerId { get; set; }
    public User Photographer { get; set; }
    public Guid? DesignerId { get; set; }
    public User Designer { get; set; }
    public Guid? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public string Description { get; set; }
    //public ScheduleSteps ScheduleStep { get; set; }
    public Guid? LocationId { get; set; }
    public Item Location { get; set; }
    public Guid PhotoTopicId { get; set; }
    public Item PhotoTopic { get; set; }
    public int Duration { get; set; }
    public decimal Cost { get; set; }
    public bool IsCanceled { get; set; }
    public Guid? CancelCauseId { get; set; }
    public Item CancelCause { get; set; }
    public string CancelDesc { get; set; }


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

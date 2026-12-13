using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Events;

namespace Studio.Domain.Entities;

public class Schedule : BaseEntity
{
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public string Date { get; set; }
    public DateTime MiladiDate { get; set; }
    public TimeSpan? Time { get; set; }
    public TimeSpan? EndTime { get; set; }
    public long? SchedulerId { get; set; }
    public User Scheduler { get; set; }
    public long? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public bool RequiredGetDeposit { get; set; } = false;
    public string Description { get; set; }
    public long? LocationId { get; set; }
    public Item Location { get; set; }
    public long? HallId { get; set; }
    public Item Hall { get; set; }
    public long PhotoTopicId { get; set; }
    public Item PhotoTopic { get; set; }
    public int Duration { get; set; }
    /// <summary>طریقه نوبت‌گیری (<see cref="Enums.Categories.BookingMethod"/>)</summary>
    public long? BookingMethodId { get; set; }
    public Item BookingMethod { get; set; }
    /// <summary>حداقل تعداد عکس</summary>
    public int? MinimumPhotoCount { get; set; }
    public decimal Cost { get; set; }
    /// <summary>Who actually arranged this appointment (execution responsibility). Not the signed-in creator; null = unknown.</summary>
    public long? ReservationPersonnelId { get; set; }
    public bool IsCanceled { get; set; }
    public DateTime? CancelTime { get; set; }
    public long? CancelCauseId { get; set; }
    public Item CancelCause { get; set; }
    public string CancelDesc { get; set; }
    public long? CanceledById { get; set; }
    public User CanceledBy { get; set; }
    public virtual ICollection<Transaction> Transactions { get; set; }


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

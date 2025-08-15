using Studio.Domain.Entities.Invoices;
using Studio.Domain.Events;

namespace Studio.Domain.Entities.Projects;

public class Project : BaseEntity<Guid>
{
    public string Title { get; set; }
    public Guid ProjectTypeId { get; set; }
    public Item ProjectType { get; set; }
    public string StartDate { get; set; }
    public DateTime StartDateMiladi { get; set; }
    public string EndDate { get; set; }
    public DateTime EndDateMiladi { get; set; }
    public Guid FamilyId { get; set; }
    public Family Family { get; set; }
    public Guid? DesginerId { get; set; }
    public User Designer { get; set; }
    public Guid? EditorId { get; set; }
    public User Editor { get; set; }
    public Guid StatusId { get; set; }
    public ProjectStatus Status { get; set; }
    public ICollection<ProjectExpense> Personnels { get; set; }
    public ICollection<ProjectExpense> Materials { get; set; }
    public ICollection<ProjectExpense> Locations { get; set; }
    public ICollection<ProjectFile> Pictures { get; set; }
    public string PicturesDirectory { get; set; }
    public Guid? DesignerStepId { get; set; }
    public Item DesignerStep { get; set; }
    public ICollection<ProjectCheckListItem> DesignerCheckList { get; set; }
    public Guid? EditorStepId { get; set; }
    public Item EditorStep { get; set; }
    public ICollection<ProjectCheckListItem> EditorCheckList { get; set; }
    public ICollection<ProjectFile> Videos { get; set; }
    public ICollection<ProjectCheckListItem> CheckList { get; set; }
    public ICollection<Invoice> Invoices { get; set; }
    public ICollection<Pay> Payments { get; set; }
    public ICollection<ProjectLog> Logs { get; set; }
    public bool IsForce { get; set; }
    public string VideosDirectory { get; set; }
    public ICollection<Schedule> Schedules { get; set; }
    public bool IsFailed { get; set; }
    public Guid? FailedReasonId { get; set; }
    public Item FailedReason { get; set; }
    public string FailedDesc { get; set; }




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

using Studio.Domain.Entities.Invoices;
using Studio.Domain.Events;

namespace Studio.Domain.Entities.Projects;

public class Project : BaseEntity
{
    public string Title { get; set; }
    public long ProjectTypeId { get; set; }
    public ProjectSubmitStatus SubmitStatus { get; set; }
    public Item ProjectType { get; set; }
    public string StartDate { get; set; }
    /// <summary>
    /// فقط موقع ثبت پروژه مقداردهی می شود و امکان ویرایش نباید داشته باشد
    /// </summary>
    public DateTime StartDateMiladi { get; set; }
    public string EndDate { get; set; }
    public DateTime? EndDateMiladi { get; set; }
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public long? DesignerId { get; set; }
    public User Designer { get; set; }
    public long? EditorId { get; set; }
    public User Editor { get; set; }
    public long StatusId { get; set; }
    public ProjectStatus Status { get; set; }
    public ICollection<ProjectExpense> ProjectExpenses { get; set; }
    public ICollection<ProjectFile> ProjectFiles { get; set; }
    public string PicturesDirectory { get; set; }
    public long? DesignerStepId { get; set; }
    public Item DesignerStep { get; set; }
    public long? EditorStepId { get; set; }
    public Item EditorStep { get; set; }
    public DateTime? LastStepChangeTime { get; set; }
    public ICollection<ProjectCheckListItem> CheckLists { get; set; }
    public ICollection<Invoice> Invoices { get; set; }
    public ICollection<Transaction> Payments { get; set; }
    public ICollection<ProjectLog> Logs { get; set; }
    public ICollection<ProjectDesc> ProjectDescs { get; set; }
    public bool IsForce { get; set; }
    public string VideosDirectory { get; set; }
    public ICollection<Schedule> Schedules { get; set; }
    public bool IsFailed { get; set; }
    public long? FailedReasonId { get; set; }
    public Item FailedReason { get; set; }
    public string FailedDesc { get; set; }
    public bool HasContract { get; set; }
    public string ContractDate { get; set; }
    public string ContractFileUrl { get; set; }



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

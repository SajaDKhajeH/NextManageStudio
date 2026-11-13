using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Tags;
using Studio.Domain.Events;

namespace Studio.Domain.Entities.Projects;

public class Project : BaseEntity
{
    public string Title { get; set; }
    public string Description { get; set; }
    public string Code { get; set; }
    public ICollection<ProjectProjectType> ProjectProjectTypes { get; set; }
    public ICollection<ProjectTime> ProjectTimes { get; set; }
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public long? EditorStepId { get; set; }
    public Item EditorStep { get; set; }
    public long StatusId { get; set; }
    public ProjectStatus Status { get; set; }
    public long? DesignerStepId { get; set; }
    public Item DesignerStep { get; set; }
    public long? AlbumDesignerStepId { get; set; }
    public Item AlbumDesignerStep { get; set; }
  

    public DateTime? LastStepChangeTime { get; set; }
    public ICollection<ProjectCheckListItem> CheckLists { get; set; }
    public ICollection<Invoice> Invoices { get; set; }
    public ICollection<Transaction> Payments { get; set; }
    public ICollection<ProjectLog> Logs { get; set; }
    public ICollection<ProjectDesc> ProjectDescs { get; set; }
    public bool IsForce { get; set; }
    public ICollection<Schedule> Schedules { get; set; }
    public ICollection<ProjectTag> ProjectTags { get; set; }
    public bool IsFailed { get; set; }
    public long? FailedReasonId { get; set; }
    public Item FailedReason { get; set; }
    public string FailedDesc { get; set; }
    public bool HasContract { get; set; }
    public string ContractDate { get; set; }
    public string ContractNumber { get; set; }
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

    #region Status (APP-106)
    // The failed fields (IsFailed, FailedReasonId, FailedDesc) and the FailedFinished status always change together.
    // Each method returns null on success, or the business-rule message when the transition is not allowed.

    /// <summary>Marks the project as failed: moves it to the FailedFinished status and records the reason.</summary>
    public string MarkFailed(ProjectStatus failedStatus, long failedReasonId, string desc)
    {
        if (failedStatus is null || failedStatus.StepKey != Enums.ProjectStatuses.FailedFinished)
            throw new ArgumentException("A FailedFinished status is required.", nameof(failedStatus));
        if (IsFailed)
            return "این پروژه قبلاً ناموفق شده";

        StatusId = failedStatus.Id;
        IsFailed = true;
        FailedReasonId = failedReasonId;
        FailedDesc = desc;
        return null;
    }

    /// <summary>Un-fails the project: clears the failed fields and moves it to <paramref name="status"/>.</summary>
    public string ReopenFromFailed(ProjectStatus status)
    {
        if (!IsFailed)
            return "این پروژه ناموفق نیست";
        var invalid = ValidateTarget(status);
        if (invalid != null)
            return invalid;

        ClearFailed();
        StatusId = status.Id;
        return null;
    }

    /// <summary>
    /// Moves the project to another (active, non-failed) status. Failing goes through <see cref="MarkFailed"/>, because
    /// it needs a reason; leaving the failed state clears the failed fields.
    /// </summary>
    public string ChangeStatus(ProjectStatus status)
    {
        if (status is null)
            throw new ArgumentNullException(nameof(status));
        if (status.Id == StatusId)
            return "پروژه در همین وضعیت است";
        var invalid = ValidateTarget(status);
        if (invalid != null)
            return invalid;

        if (IsFailed)
            ClearFailed();
        StatusId = status.Id;
        return null;
    }

    private static string ValidateTarget(ProjectStatus status)
    {
        if (status is null)
            throw new ArgumentNullException(nameof(status));
        if (status.StepKey == Enums.ProjectStatuses.FailedFinished)
            return "برای ناموفق کردن پروژه از گزینه «عدم موفقیت» استفاده کنید و علت را مشخص کنید";
        if (!status.Active)
            return "وضعیت انتخاب‌شده غیرفعال است";
        return null;
    }

    private void ClearFailed()
    {
        IsFailed = false;
        FailedReasonId = null;
        FailedDesc = null;
    }
    #endregion
}

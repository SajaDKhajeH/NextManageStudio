using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities.Flows;

/// <summary>
/// A flow (روند) the studio builds itself: when <see cref="Trigger"/> happens and the conditions hold, the
/// <see cref="Actions"/> run on their own. Ids of steps, statuses, types and people are kept without foreign keys, so a flow
/// never keeps one from being deleted; a flow that points to a missing one does nothing and says so.
/// </summary>
public class Flow : BaseEntity
{
    public const int TitleMaxLength = 100;

    public string Title { get; set; }
    public bool Enabled { get; set; }
    public FlowTrigger Trigger { get; set; }
    public long? StepId { get; set; }
    public long? StatusId { get; set; }
    /// <summary><see cref="FlowTrigger.DepositPaid"/> only, in the money unit of the studio. Null = any amount.</summary>
    public decimal? MinDeposit { get; set; }
    /// <summary>Empty = every project type.</summary>
    public List<long> ProjectTypeIds { get; set; } = [];
    /// <summary>Empty = whatever the status is.</summary>
    public List<long> CurrentStatusIds { get; set; } = [];
    public ICollection<FlowAction> Actions { get; set; } = [];
}

/// <summary>One action of a flow. The row of a kind keeps its id when the flow is edited: queued SMS point to it.</summary>
public class FlowAction : ITenantOwned
{
    public const int TextMaxLength = 1000;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public long FlowId { get; set; }
    public Flow Flow { get; set; }
    public FlowActionKind Kind { get; set; }
    public long? StatusId { get; set; }
    /// <summary>Why the project failed (<see cref="Categories.FailedProjectReason"/>).</summary>
    public long? ReasonId { get; set; }
    public string Text { get; set; }
    public bool ToFather { get; set; }
    public bool ToMother { get; set; }
    public bool ToManagers { get; set; }
    public bool ToSecretaries { get; set; }
    /// <summary>The designers and editors of the project's work.</summary>
    public bool ToWorkers { get; set; }
    public List<long> UserIds { get; set; } = [];
    /// <summary>SMS only: send again when the same project sets the flow off again.</summary>
    public bool Repeat { get; set; }
}

/// <summary>
/// Something happened that may start or undo a flow. Written by <c>FlowEventInterceptor</c> in the save of the change, only while
/// the studio has a flow that is on, and removed by the worker once it is dealt with.
/// </summary>
public class FlowEvent : ITenantOwned
{
    public const int MaxAttempts = 5;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public FlowEventKind Kind { get; set; }
    public long? ProjectId { get; set; }
    /// <summary>Navigation, so an event of a brand-new project gets its id in the same save.</summary>
    public Project Project { get; set; }
    public long? ScheduleId { get; set; }
    public Schedule Schedule { get; set; }
    public ProjectWorkKind? Work { get; set; }
    public long? FromId { get; set; }
    public long? ToId { get; set; }
    public DateTime AtUtc { get; set; }
    public long? ById { get; set; }
    public int Attempts { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
}

/// <summary>History: one run of one flow, what it did, and what is needed to take it back.</summary>
public class FlowRun : ITenantOwned
{
    public const int ReasonMaxLength = 300;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public long FlowId { get; set; }
    public string FlowTitle { get; set; }
    public FlowTrigger Trigger { get; set; }
    /// <summary>What set it off, as a sentence.</summary>
    public string Reason { get; set; }
    public long? ProjectId { get; set; }
    public long? ScheduleId { get; set; }
    public DateTime AtUtc { get; set; }
    /// <summary>Who made the change that set it off; null for the system.</summary>
    public long? ById { get; set; }
    public FlowRunState State { get; set; }
    public List<FlowRunResult> Results { get; set; } = [];

    /// <summary>The step the card must not go back before; the run is undone when it does.</summary>
    public long? StepId { get; set; }
    public ProjectWorkKind? Work { get; set; }
    /// <summary>Set when the flow changed the status: from which, to which.</summary>
    public long? FromStatusId { get; set; }
    public long? ToStatusId { get; set; }
    public bool CreatedProject { get; set; }
    public DateTime? UndoneAtUtc { get; set; }
}

public class FlowRunResult
{
    public FlowActionKind Kind { get; set; }
    public bool Done { get; set; }
    public string Text { get; set; }
}

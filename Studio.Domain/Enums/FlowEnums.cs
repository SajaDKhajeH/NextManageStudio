namespace Studio.Domain.Enums;

/// <summary>What starts a flow («وقتی»). Values are persisted: never renumber.</summary>
public enum FlowTrigger : byte
{
    /// <summary>A card of the photo, film or album board moved forward into <c>Flow.StepId</c>.</summary>
    StepReached = 1,
    /// <summary>Every active work of the project stands in the last step of its board.</summary>
    AllWorkDone = 2,
    /// <summary>A person put the project into <c>Flow.StatusId</c>.</summary>
    StatusReached = 3,
    /// <summary>The deposits of an appointment reached the flow's minimum.</summary>
    DepositPaid = 4,
    ScheduleCanceled = 5,
}

/// <summary>What a flow does («آن‌وقت»). A flow holds each kind at most once; they run in this order. Never renumber.</summary>
public enum FlowActionKind : byte
{
    CreateProject = 1,
    ChangeStatus = 2,
    FailProject = 3,
    Alert = 4,
    CustomerSms = 5,
    StaffSms = 6,
}

/// <summary>What happened, as recorded in the same save as the change itself.</summary>
public enum FlowEventKind : byte
{
    StepChanged = 1,
    StatusChanged = 2,
    DepositChanged = 3,
    ScheduleCanceled = 4,
    ScheduleRestored = 5,
    /// <summary>A photo, film or album work of the project was switched on or off.</summary>
    WorkChanged = 6,
}

public enum FlowRunState : byte
{
    Done = 1,
    /// <summary>At least one action could not be done; the reason is in the run.</summary>
    Partly = 2,
    /// <summary>What set it off was taken back, and what could be undone was undone.</summary>
    Undone = 3,
}

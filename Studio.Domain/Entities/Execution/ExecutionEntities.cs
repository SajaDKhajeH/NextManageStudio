using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities.Execution;

// Execution responsibilities (رزرواسیون، پذیرش، انتخاب عکس …) — who does the work of a project time.
// They are not authorization roles (Domain.Entities.Role) and grant no access to anything.

/// <summary>A responsibility of the tenant's catalog. Never deleted: deactivating keeps its history.</summary>
public class ExecutionRole : BaseTenantEntity
{
    /// <summary><see cref="SystemKey"/> of the role that receives the appointment's reservation performer.</summary>
    public const string ReservationKey = "reservation";
    public const string ReceptionKey = "reception";
    public const string PhotoSelectionKey = "photo-selection";

    public string Title { get; set; }
    /// <summary>Set only on the seeded roles; a renamed role keeps its key.</summary>
    public string SystemKey { get; set; }
    public int DisplayOrder { get; set; }
    public bool Active { get; set; }
    public bool Required { get; set; }
    public bool Visible { get; set; } = true;
    public bool CommissionEligible { get; set; }
    /// <summary>Comma separated project type ids; empty = every type.</summary>
    public string ProjectTypeIds { get; set; }
    public int Version { get; set; } = 1;
}

/// <summary>A staff member who may be given the role. Affects future assignments only.</summary>
public class ExecutionRoleEligibility : BaseTenantEntity
{
    public long ExecutionRoleId { get; set; }
    public long UserId { get; set; }
}

/// <summary>Planned responsibility of one person in one project time. It is not evidence that the work was done.</summary>
public class ExecutionAssignment : BaseTenantEntity
{
    public long ProjectTimeId { get; set; }
    public ProjectTime ProjectTime { get; set; }
    public long ExecutionRoleId { get; set; }
    public long UserId { get; set; }
    /// <summary>The appointment this assignment was copied from (reservation performer).</summary>
    public long? SourceScheduleId { get; set; }
}

/// <summary>
/// The confirmed completion of a role for one project time — at most one per (time, role), so entering a status again
/// does not count the work twice.
/// </summary>
public class ExecutionActivity : BaseTenantEntity
{
    public long ProjectId { get; set; }
    public long ProjectTimeId { get; set; }
    public long ExecutionRoleId { get; set; }
    public long? ProjectStatusId { get; set; }
    public DateTime CompletedAtUtc { get; set; }
    /// <summary>Tehran calendar day of <see cref="CompletedAtUtc"/> as yyyy/MM/dd (report filter).</summary>
    public string CompletedDate { get; set; }
    /// <summary>The signed-in user who recorded it; not necessarily a performer.</summary>
    public long ActorUserId { get; set; }
    public int Version { get; set; } = 1;
    public ICollection<ExecutionActivityPerformer> Performers { get; set; } = new List<ExecutionActivityPerformer>();
    public ICollection<ExecutionActivityEvent> Events { get; set; } = new List<ExecutionActivityEvent>();
}

public class ExecutionActivityPerformer : BaseTenantEntity
{
    public long ExecutionActivityId { get; set; }
    public long UserId { get; set; }
}

/// <summary>Append-only history of an activity (confirmation and corrections).</summary>
public class ExecutionActivityEvent : BaseTenantEntity
{
    public long ExecutionActivityId { get; set; }
    public long ActorUserId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public string Description { get; set; }
}

/// <summary>Entering <see cref="ProjectStatusId"/> asks who performed <see cref="ExecutionRoleId"/>.</summary>
public class ExecutionStatusMapping : BaseTenantEntity
{
    public long ProjectStatusId { get; set; }
    public long ExecutionRoleId { get; set; }
    public bool Required { get; set; }
    /// <summary>Comma separated project type ids; empty = every type.</summary>
    public string ProjectTypeIds { get; set; }
}

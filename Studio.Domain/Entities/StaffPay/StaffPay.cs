namespace Studio.Domain.Entities.StaffPay;

// Staff pay. Rows are never edited in place: a change removes the row (RemovedAtUtc) and adds another, so who set which
// rate and when stays readable. Dates are Persian days, "1405/10/01". No foreign keys to people: the history outlives them.

/// <summary>One row per studio, made on the first save. No row = pay is not set up yet.</summary>
public class StaffPaySettings : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>Work of an earlier day is ignored, so old work is not suddenly owed.</summary>
    public string StartDate { get; set; }
    /// <summary>The preparation step at which photo work counts as finished; later steps count too.</summary>
    public long? PhotoDoneStepId { get; set; }
    public long? VideoDoneStepId { get; set; }
    public long? AlbumDoneStepId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public long UpdatedById { get; set; }
}

/// <summary>The roles whose people get a fixed monthly salary.</summary>
public class StaffPaySalaryRole : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public byte RoleId { get; set; }
}

/// <summary>
/// How one kind of work is paid from <see cref="EffectiveFrom"/> on: for a role, or as an exception for a person, a project
/// type, or both.
/// </summary>
public class StaffPayRule : ITenantOwned
{
    public const int MaxTiers = 4;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public byte RoleId { get; set; }
    public StaffPayWork Work { get; set; }
    public long? UserId { get; set; }
    public long? ProjectTypeId { get; set; }
    public string EffectiveFrom { get; set; }
    public StaffPayMethod Method { get; set; }
    public StaffPayUnit Unit { get; set; }
    /// <summary>Money per unit, or the percent. With tiers: the first tier's.</summary>
    public decimal Rate { get; set; }
    /// <summary>The unit of the money amounts of this row.</summary>
    public bool IsToman { get; set; }
    public StaffPayPercentBase PercentBase { get; set; } = StaffPayPercentBase.AfterDiscount;
    public StaffPayEarnWhen EarnWhen { get; set; } = StaffPayEarnWhen.WorkDone;
    /// <summary>With <see cref="StaffPayEarnWhen.ProjectStatus"/>.</summary>
    public long? ProjectStatusId { get; set; }
    /// <summary>The tiers after the first, as <c>[{"above":500,"rate":18000}]</c>; null = no tiers.</summary>
    public string TiersJson { get; set; }
    /// <summary>Films: a fixed amount for some clip types, as <c>[{"clipTypeId":1,"amount":600000}]</c>; null = none.</summary>
    public string ClipAmountsJson { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public long CreatedById { get; set; }
    public DateTime? RemovedAtUtc { get; set; }
    public long? RemovedById { get; set; }
}

/// <summary>A person's monthly salary in one role, from <see cref="FromMonth"/> ("1405/10") on. Zero ends it.</summary>
public class StaffPaySalary : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public byte RoleId { get; set; }
    public long UserId { get; set; }
    public string FromMonth { get; set; }
    public decimal Amount { get; set; }
    public bool IsToman { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public long CreatedById { get; set; }
    public DateTime? RemovedAtUtc { get; set; }
    public long? RemovedById { get; set; }
}

/// <summary>
/// An amount an Admin set by hand for one work, which replaces the rule. Team rows of a project carry theirs in
/// <c>ProjectStaff.Fee</c> instead.
/// </summary>
public class StaffPayManualAmount : ITenantOwned
{
    public const int ReasonMaxLength = 300;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public byte RoleId { get; set; }
    public StaffPayWork Work { get; set; }
    /// <summary>Id of the appointment, photo, album or film.</summary>
    public long SourceId { get; set; }
    public long UserId { get; set; }
    public decimal Amount { get; set; }
    public bool IsToman { get; set; }
    /// <summary>«بدون دستمزد».</summary>
    public bool NoPay { get; set; }
    public string Reason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public long CreatedById { get; set; }
    public DateTime? RemovedAtUtc { get; set; }
    public long? RemovedById { get; set; }
}

namespace Studio.Domain.Entities.StaffWork;

/// <summary>
/// One change or deletion a staff member made, with the values before and after (<see cref="Fields"/>), for «کار پرسنل».
/// Append-only and written in the save of the change itself. History without foreign keys, and with the titles of that moment:
/// it must outlive what it speaks of. Recorded since 2027-01; older changes are unknown.
/// </summary>
public class StaffEdit : ITenantOwned
{
    public const int TitleMaxLength = 200;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public DateTime AtUtc { get; set; }
    public long UserId { get; set; }
    /// <summary>The platform's support made it while signed in as this user.</summary>
    public bool BySupport { get; set; }
    public StaffEditSubject Subject { get; set; }
    public StaffEditKind Kind { get; set; }
    public long SubjectId { get; set; }
    /// <summary>What names the thing for people: invoice number, project code, customer.</summary>
    public string Title { get; set; }
    public long? FamilyId { get; set; }
    public long? ProjectId { get; set; }
    public ICollection<StaffEditField> Fields { get; set; } = [];
}

/// <summary>One field of a <see cref="StaffEdit"/>. Amounts have columns of their own, so that a change of the money unit can convert them.</summary>
public class StaffEditField : ITenantOwned
{
    public const int LabelMaxLength = 100;
    public const int TextMaxLength = 500;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public long StaffEditId { get; set; }
    public StaffEdit StaffEdit { get; set; }
    public string Label { get; set; }
    public string FromText { get; set; }
    public string ToText { get; set; }
    public decimal? FromAmount { get; set; }
    public decimal? ToAmount { get; set; }
}

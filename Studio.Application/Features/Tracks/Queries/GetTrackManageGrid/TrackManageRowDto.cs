namespace Studio.Application.Features.Tracks.Queries.GetTrackManageGrid;

public class TrackManageRowDto
{
    public long TrackId { get; set; }
    public long FamilyId { get; set; }
    public string FamilyTitle { get; set; }
    public bool CanViewCustomerProfile { get; set; }
    public long TypeId { get; set; }
    public string TypeTitle { get; set; }
    public bool IsCaseClosed { get; set; }
    /// <summary>Null while the case is open.</summary>
    public bool? Success { get; set; }
    public long? FailureReasonId { get; set; }
    public string FailureReasonTitle { get; set; }
    public string LastTrackDate { get; set; }
    public string LastTrackTime { get; set; }
    public long? LastTrackById { get; set; }
    public string LastTrackByName { get; set; }
    public string LastTrackDesc { get; set; }
    public string NextDate { get; set; }
    public string NextTime { get; set; }
    public long? CauserId { get; set; }
    public string CauserName { get; set; }
    public string CreationTime { get; set; }
    /// <summary>Server-decided: whether the current user may delete the whole case.</summary>
    public bool CanDelete { get; set; }
}

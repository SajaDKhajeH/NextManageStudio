namespace Studio.Application.Features.Tracks.Queries.GetMyFollowupsForCurrentUser;

public class MyFollowupItemDto
{
    public long TrackId { get; set; }
    public long FamilyId { get; set; }
    public string FamilyTitle { get; set; }
    public string TypeTitle { get; set; }
    public long DetailId { get; set; }
    public string NextDate { get; set; }
    public string NextTime { get; set; }
    public string NextTrackByName { get; set; }
    public string FatherPhone { get; set; }
    public string Desc { get; set; }
    public long LastTrackBy { get; set; }
    public bool IsToday { get; set; }
    public bool IsOverdue { get; set; }
    public bool IsCompleted { get; set; }
}

namespace Studio.Application.Features.Tracks.Queries.GetOpenTrackListByFamilyId;

public class OpenTrackRowDto
{
    public long TrackId { get; set; }
    public long FamilyId { get; set; }
    public string TypeTitle { get; set; }
    public string CreationTime { get; set; }
    public string CauserName { get; set; }
    public long? LastTrackBy { get; set; }
    public string LastTrackByName { get; set; }
    public string LastTrackDesc { get; set; }
    public string LastTrackDate { get; set; }
    public string LastTrackTime { get; set; }
    public string LastTrackNextDate { get; set; }
    public string LastTrackNextTime { get; set; }
}

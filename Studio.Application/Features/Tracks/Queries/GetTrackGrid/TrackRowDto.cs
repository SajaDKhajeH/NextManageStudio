namespace Studio.Application.Features.Tracks.Queries.GetTrackGrid;

public class TrackRowDto
{
    public long TrackId { get; set; }
    public string FamilyTitle { get; set; }
    public string TypeTitle { get; set; }
    public string StatusTitle { get; set; }
    public string Causer { get; set; }
    public string CreationDateTime { get; set; }
    public string LastTrackDateTime { get; set; }
    public string LastTrackBy { get; set; }
    public long? LastTrackById { get; set; }
    public string LastTrackDesc { get; set; }
    public bool IsCaseClosed { get; set; }
}

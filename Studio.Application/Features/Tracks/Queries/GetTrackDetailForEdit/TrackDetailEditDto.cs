namespace Studio.Application.Features.Tracks.Queries.GetTrackDetailForEdit;

public class TrackDetailEditDto
{
    public long ResponsibleId { get; set; }
    public string Desc { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public string NextDate { get; set; }
    public string NextTime { get; set; }
}

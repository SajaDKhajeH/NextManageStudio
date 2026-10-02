namespace Studio.Application.Features.Tracks.Queries.GetTrackDetailByTrackId;

public class TrackDetailRowDto
{
    public long DetailId { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public string Desc { get; set; }
    public string TrackByName { get; set; }
    public string NextDate { get; set; }
    public string NextTime { get; set; }
    public string NextTrackByName { get; set; }
}

using Studio.Shared.Dtos;

namespace Studio.Application.Features.Tracks.Queries.GetTrackGrid;

public class GetTrackGridQuery : IRequest<PaginatedResultDto<TrackRowDto>>
{
    public int page { get; set; } = 1;
    public int perPage { get; set; } = 5;
    public string searchText { get; set; }
    public string fromDate { get; set; }
    public string toDate { get; set; }
    public string Type { get; set; }
    public string LastTrackBy { get; set; }
    public string family { get; set; }
    public string ReasonFailure { get; set; }
}

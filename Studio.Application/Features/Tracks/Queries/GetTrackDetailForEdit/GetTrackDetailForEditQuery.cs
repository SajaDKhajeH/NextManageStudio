namespace Studio.Application.Features.Tracks.Queries.GetTrackDetailForEdit;

public record GetTrackDetailForEditQuery(long detailId) : IRequest<Result<TrackDetailEditDto>>;

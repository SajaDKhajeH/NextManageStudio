namespace Studio.Application.Features.Tracks.Queries.GetTrackDetailByTrackId;

public record GetTrackDetailByTrackIdQuery(long trackId) : IRequest<Result<List<TrackDetailRowDto>>>;

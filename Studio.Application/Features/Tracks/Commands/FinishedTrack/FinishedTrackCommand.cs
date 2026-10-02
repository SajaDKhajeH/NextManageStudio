namespace Studio.Application.Features.Tracks.Commands.FinishedTrack;

public record FinishedTrackCommand(long trackId, bool success, string reson) : IRequest<Result>;

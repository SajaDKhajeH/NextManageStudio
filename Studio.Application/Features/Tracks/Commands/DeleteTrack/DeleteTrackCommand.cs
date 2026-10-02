namespace Studio.Application.Features.Tracks.Commands.DeleteTrack;

public record DeleteTrackCommand(long trackId) : IRequest<Result>;

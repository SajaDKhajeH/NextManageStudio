namespace Studio.Application.Features.Tracks.Commands.DeleteTrackDetail;

public record DeleteTrackDetailCommand(long detailId) : IRequest<Result>;

namespace Studio.Application.Features.Tracks.Commands.CreateTrack;

public record CreateTrackCommand(string familyId, string caseType) : IRequest<Result<long>>;

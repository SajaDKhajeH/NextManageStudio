namespace Studio.Application.Features.Tracks.Queries.GetOpenTrackListByFamilyId;

public record GetOpenTrackListByFamilyIdQuery(string familyId) : IRequest<Result<List<OpenTrackRowDto>>>;

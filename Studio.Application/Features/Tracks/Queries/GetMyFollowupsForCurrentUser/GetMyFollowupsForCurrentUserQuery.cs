namespace Studio.Application.Features.Tracks.Queries.GetMyFollowupsForCurrentUser;

public record GetMyFollowupsForCurrentUserQuery : IRequest<Result<List<MyFollowupItemDto>>>;

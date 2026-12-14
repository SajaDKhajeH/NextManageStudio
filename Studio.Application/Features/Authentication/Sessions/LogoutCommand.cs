using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Authentication.Sessions;

/// <summary>Ends the session of a refresh token. Works with an expired access token; unknown tokens are ignored.</summary>
public sealed record LogoutCommand(string RefreshToken) : IRequest<Result>;

public sealed class LogoutCommandHandler(IUserSessionStore store, TimeProvider timeProvider)
    : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken ct)
    {
        if (SessionSecrets.TrySplit(request.RefreshToken, out var key, out _)
            && await store.FindByRefreshKeyAsync(SessionSecrets.Hash(key), ct) is { RevokedUtc: null } session)
            await store.RevokeAsync(session.Id, SessionRevokeReasons.Logout, timeProvider.GetUtcNow().UtcDateTime, ct);

        return Result.Ok();
    }
}

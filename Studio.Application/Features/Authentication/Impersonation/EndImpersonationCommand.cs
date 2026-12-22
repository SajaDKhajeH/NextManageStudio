using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Sessions;

namespace Studio.Application.Features.Authentication.Impersonation;

/// <summary>Ends the caller's own support session.</summary>
public sealed record EndImpersonationCommand : IRequest<Result>;

public sealed class EndImpersonationCommandHandler(
    IStudioUnitOfWork uow,
    IUserSessionStore sessions,
    IImpersonationStore grants,
    ICurrentUserService currentUser,
    TimeProvider timeProvider,
    ILogger<EndImpersonationCommandHandler> logger)
    : IRequestHandler<EndImpersonationCommand, Result>
{
    public async Task<Result> Handle(EndImpersonationCommand request, CancellationToken ct)
    {
        if (currentUser.ImpersonatorUserName is not { } impersonator || currentUser.SessionId is not { } sid)
            return Result.Invalid("این نشست، نشست پشتیبانی نیست");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        await sessions.StageRevokeAsync(currentUser.UserId, sid, SessionRevokeReasons.Logout, now, ct);
        await grants.StageEndAsync(sid, now, ct);
        var saved = await uow.SaveChangesAsync(ct);
        if (saved.Success)
            logger.LogInformation("Impersonation ended by {ImpersonatedBy}: session {Sid}", impersonator, sid);
        return saved;
    }
}

using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Users.StaffManagement;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Authentication.Sessions;

using Roles = Studio.Domain.Enums.Roles; // Features.Roles (namespace) would shadow the enum

public class UserSessionDto
{
    public Guid Sid { get; set; }
    public bool Current { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime LastSeenUtc { get; set; }
    public string Ip { get; set; }
    public string UserAgent { get; set; }
}

/// <summary>Active sessions of the caller, or of <see cref="UserId"/> for an Admin.</summary>
public sealed record GetUserSessionsQuery(long? UserId = null) : IRequest<Result<List<UserSessionDto>>>;

public sealed record RevokeSessionCommand(Guid Sid, long? UserId = null) : IRequest<Result>;

/// <param name="KeepCurrent">Own sessions only: leave this browser signed in.</param>
public sealed record RevokeAllSessionsCommand(long? UserId = null, bool KeepCurrent = false) : IRequest<Result>;

public sealed class ManageSessionsHandler(
    IStudioUnitOfWork uow,
    IUserSessionStore store,
    ICurrentUserService currentUser,
    IStaffManagementGuard guard,
    TimeProvider timeProvider,
    ITwoFactorStore twoFactorStore,
    ILoginAuditLogger audit,
    IOptions<DemoOptions> demo)
    : IRequestHandler<GetUserSessionsQuery, Result<List<UserSessionDto>>>,
      IRequestHandler<RevokeSessionCommand, Result>,
      IRequestHandler<RevokeAllSessionsCommand, Result>
{
    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<List<UserSessionDto>>> Handle(GetUserSessionsQuery request, CancellationToken ct)
    {
        // The demo's accounts are shared: the list would show the other visitors (DemoOptions).
        if (demo.Value.Enabled)
            return Result<List<UserSessionDto>>.Forbidden(DemoOptions.RefusedMessage);

        var (userId, allowed) = await TargetAsync(request.UserId, ct);
        if (!allowed.Success)
            return allowed.Failed<List<UserSessionDto>>();

        var sessions = await store.ListActiveAsync(userId, UtcNow, ct);
        return Result<List<UserSessionDto>>.Ok(sessions.Select(x => new UserSessionDto
        {
            Sid = x.Sid,
            Current = x.Sid == currentUser.SessionId,
            CreatedUtc = DateTime.SpecifyKind(x.CreatedUtc, DateTimeKind.Utc),
            LastSeenUtc = DateTime.SpecifyKind(x.LastSeenUtc, DateTimeKind.Utc),
            Ip = x.Ip,
            UserAgent = x.UserAgent
        }).ToList());
    }

    public async Task<Result> Handle(RevokeSessionCommand request, CancellationToken ct)
    {
        // One visitor must not sign the others out.
        if (demo.Value.Enabled)
            return Result.Forbidden(DemoOptions.RefusedMessage);

        var (userId, allowed) = await TargetAsync(request.UserId, ct);
        if (!allowed.Success)
            return allowed;

        var reason = userId == currentUser.UserId ? SessionRevokeReasons.ByUser : SessionRevokeReasons.ByAdmin;
        if (!await store.StageRevokeAsync(userId, request.Sid, reason, UtcNow, ct))
            return Result.NotFound("نشست یافت نشد");

        var saved = await uow.SaveChangesAsync(ct);
        if (saved.Success)
            await LogAsync(userId, SecurityEvents.SessionRevoked, SecurityEvents.SessionRevokedByAdmin);
        return saved;
    }

    public async Task<Result> Handle(RevokeAllSessionsCommand request, CancellationToken ct)
    {
        if (demo.Value.Enabled)
            return Result.Forbidden(DemoOptions.RefusedMessage);

        var (userId, allowed) = await TargetAsync(request.UserId, ct);
        if (!allowed.Success)
            return allowed;

        var own = userId == currentUser.UserId;
        await store.StageRevokeAllAsync(userId, own && request.KeepCurrent ? currentUser.SessionId : null,
            own ? SessionRevokeReasons.ByUser : SessionRevokeReasons.ByAdmin, UtcNow, ct);
        await twoFactorStore.StageForgetDevicesAsync(userId, ct); // "sign out everywhere" asks for the code again
        var saved = await uow.SaveChangesAsync(ct);
        if (saved.Success)
            await LogAsync(userId, SecurityEvents.SignedOutEverywhere, SecurityEvents.SignedOutEverywhereByAdmin);
        return saved;
    }

    private Task LogAsync(long userId, SecurityEvents own, SecurityEvents byAdmin)
        => audit.LogEventAsync(userId == currentUser.UserId
            ? new SecurityAuditEntry(own, userId)
            : new SecurityAuditEntry(byAdmin, userId, currentUser.UserId));

    private async Task<(long UserId, Result Allowed)> TargetAsync(long? requested, CancellationToken ct)
    {
        if (requested is not { } userId || userId == currentUser.UserId)
            return (currentUser.UserId, Result.Ok());
        if (currentUser.Role != Roles.Admin)
            return (userId, Result.Forbidden("فقط مدیر سیستم می‌تواند نشست دیگران را مدیریت کند"));

        return (userId, await guard.CanManageUserAsync(userId, allowSelf: false, ct));
    }
}

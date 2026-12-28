using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Queries.Login;

namespace Studio.Application.Features.Authentication.Sessions;

/// <summary>Replaces the caller's session by one in another of their roles; the absolute end stays.</summary>
public sealed record SwitchRoleCommand(string Role) : IRequest<Result<StaffTokenDto>>;

public sealed class SwitchRoleCommandHandler(
    IStudioUnitOfWork uow,
    IUserSessionStore store,
    StaffSessionIssuer sessions,
    ICurrentUserService currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<SwitchRoleCommand, Result<StaffTokenDto>>
{
    public async Task<Result<StaffTokenDto>> Handle(SwitchRoleCommand request, CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var current = !sessions.Enabled || currentUser.SessionId is not { } sid
            ? null
            : (await store.ListActiveAsync(currentUser.UserId, now, ct)).FirstOrDefault(x => x.Sid == sid);
        if (current == null)
            return Result<StaffTokenDto>.Unauthorized(RefreshSessionCommandHandler.EndedMessage);

        var user = await store.FindUserAsync(currentUser.UserId, ct);
        var role = user == null ? null : LoginRoles.Offered(user.Roles).FirstOrDefault(x => string.Equals(x.Name, request.Role, StringComparison.OrdinalIgnoreCase));
        if (role == null)
            return Result<StaffTokenDto>.Forbidden("این نقش برای شما تعریف نشده است");

        await store.StageRevokeAsync(user.UserId, current.Sid, SessionRevokeReasons.RoleSwitched, now, ct);
        var loginUser = new LoginUserDto { Id = user.UserId, UserName = user.UserName, FullName = user.FullName, Roles = [role] };
        var tokens = sessions.Start(loginUser, role, rememberMe: false, current.AbsoluteExpiresUtc);

        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result<StaffTokenDto>.Ok(tokens) : Result<StaffTokenDto>.Failed(saved.Message);
    }
}

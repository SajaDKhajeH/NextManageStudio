using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Authentication.Sessions;

using Roles = Studio.Domain.Enums.Roles; // Features.Roles (namespace) would shadow the enum

/// <summary>Second step of a multi-role sign-in: the login ticket stands in for the password.</summary>
public sealed record SelectRoleCommand(string LoginTicket, string Role) : IRequest<Result<LoginUserDto>>;

public sealed class SelectRoleCommandHandler(
    IStudioUnitOfWork uow,
    IUserSessionStore store,
    StaffSessionIssuer sessions,
    ILoginAuditLogger auditLogger,
    TimeProvider timeProvider)
    : IRequestHandler<SelectRoleCommand, Result<LoginUserDto>>
{
    internal const string ExpiredMessage = "مهلت انتخاب نقش تمام شده است. دوباره وارد شوید.";

    public async Task<Result<LoginUserDto>> Handle(SelectRoleCommand request, CancellationToken ct)
    {
        if (!sessions.Enabled || string.IsNullOrEmpty(request.LoginTicket))
            return Result<LoginUserDto>.Unauthorized(ExpiredMessage);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var ticket = await store.FindTicketAsync(SessionSecrets.Hash(request.LoginTicket), now, ct);
        var user = ticket == null ? null : await store.FindUserAsync(ticket.UserId, ct);
        if (user == null || ticket.AwaitingSecondFactor)
            return Result<LoginUserDto>.Unauthorized(ExpiredMessage);

        var role = LoginRoles.Offered(user.Roles).FirstOrDefault(x => string.Equals(x.Name, request.Role, StringComparison.OrdinalIgnoreCase));
        if (role == null)
            return Result<LoginUserDto>.Invalid("نقش انتخاب‌شده معتبر نیست!");

        if (!await store.TryConsumeTicketAsync(ticket.Id, ct))
            return Result<LoginUserDto>.Unauthorized(ExpiredMessage);

        var loginUser = new LoginUserDto
        {
            Id = user.UserId,
            UserName = user.UserName,
            FullName = user.FullName,
            Roles = [role]
        };
        var tokens = sessions.Start(loginUser, role, ticket.RememberMe);
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result<LoginUserDto>.Failed(saved.Message);

        loginUser.Token = tokens.Token;
        loginUser.RefreshToken = tokens.RefreshToken;
        loginUser.RefreshExpiresInSeconds = tokens.RefreshExpiresInSeconds;

        Roles? auditRole = Enum.IsDefined(typeof(Roles), role.Id) ? (Roles)role.Id : null;
        await auditLogger.LogAsync(new LoginAuditEntry(
            LoginMethods.Password, LoginOutcomes.Succeeded, user.UserName, user.UserId, auditRole), ct);
        return Result<LoginUserDto>.Ok(loginUser);
    }
}

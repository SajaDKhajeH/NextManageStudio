using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Authentication.TwoFactor;

using Roles = Studio.Domain.Enums.Roles; // Features.Roles (namespace) would shadow the enum

// The second step of a sign-in. The login ticket Login returned proves the password.

public sealed record VerifyTwoFactorCommand(string LoginTicket, string Code, bool RememberDevice = false)
    : IRequest<Result<LoginUserDto>>;

/// <summary>Forced setup of an Admin whose grace period is over.</summary>
public sealed record SetupTwoFactorByTicketCommand(string LoginTicket) : IRequest<Result<TwoFactorSetupDto>>;

public sealed record ConfirmTwoFactorByTicketCommand(string LoginTicket, string Code) : IRequest<Result<LoginUserDto>>;

public sealed class TwoFactorSignInHandler(
    IStudioUnitOfWork uow,
    IUserSessionStore sessionStore,
    ITwoFactorStore store,
    TwoFactorService twoFactor,
    StaffSessionIssuer sessions,
    ILoginAuditLogger auditLogger,
    IOptionsMonitor<TwoFactorOptions> options,
    TimeProvider timeProvider)
    : IRequestHandler<VerifyTwoFactorCommand, Result<LoginUserDto>>,
      IRequestHandler<SetupTwoFactorByTicketCommand, Result<TwoFactorSetupDto>>,
      IRequestHandler<ConfirmTwoFactorByTicketCommand, Result<LoginUserDto>>
{
    internal const string ExpiredMessage = "مهلت ورود تمام شده است. دوباره نام کاربری و رمز را وارد کنید.";

    private sealed record Pending(LoginTicket Ticket, SessionUser User, UserTwoFactor Row);

    public async Task<Result<LoginUserDto>> Handle(VerifyTwoFactorCommand request, CancellationToken ct)
    {
        var pending = await FindAsync(request.LoginTicket, ct);
        if (pending?.Row?.Secret == null)
            return Result<LoginUserDto>.Unauthorized(ExpiredMessage);

        var (refused, pauses) = await RegisterAttemptAsync(pending, ct);
        if (refused != null)
            return refused;
        if (!await twoFactor.TryUseCodeAsync(pending.Row, request.Code, ct))
            return await WrongCodeAsync(pending.User, pauses, ct);

        await twoFactor.ForgetGuessesAsync(pending.User.UserId, ct);
        if (!await store.TryPassTicketAsync(pending.Ticket.Id, ct))
            return Result<LoginUserDto>.Unauthorized(ExpiredMessage);

        var dto = Describe(pending.User);
        if (request.RememberDevice)
            dto.DeviceToken = twoFactor.TrustDevice(pending.User.UserId, await PasswordHashAsync(pending.User.UserId, ct));

        if (dto.Roles.Count == 1)
        {
            if (!await sessionStore.TryConsumeTicketAsync(pending.Ticket.Id, ct))
                return Result<LoginUserDto>.Unauthorized(ExpiredMessage);
            Start(dto, pending.Ticket.RememberMe);
        }
        else
        {
            dto.LoginTicket = request.LoginTicket; // now good for SelectRole
        }

        return await FinishAsync(dto, ct);
    }

    public async Task<Result<TwoFactorSetupDto>> Handle(SetupTwoFactorByTicketCommand request, CancellationToken ct)
    {
        var pending = await FindAsync(request.LoginTicket, ct);
        if (pending == null || pending.Row?.Secret != null)
            return Result<TwoFactorSetupDto>.Unauthorized(ExpiredMessage);

        var setup = await twoFactor.BeginSetupAsync(pending.User.UserId, pending.User.UserName, ct);
        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result<TwoFactorSetupDto>.Ok(setup) : Result<TwoFactorSetupDto>.Failed(saved.Message);
    }

    public async Task<Result<LoginUserDto>> Handle(ConfirmTwoFactorByTicketCommand request, CancellationToken ct)
    {
        var pending = await FindAsync(request.LoginTicket, ct);
        if (pending?.Row?.PendingSecret == null || pending.Row.Secret != null)
            return Result<LoginUserDto>.Unauthorized(ExpiredMessage);

        var (refused, pauses) = await RegisterAttemptAsync(pending, ct);
        if (refused != null)
            return refused;
        var codes = await twoFactor.TryConfirmSetupAsync(pending.Row, request.Code, ct);
        if (codes == null)
            return await WrongCodeAsync(pending.User, pauses, ct);

        await twoFactor.ForgetGuessesAsync(pending.User.UserId, ct);
        if (!await store.TryPassTicketAsync(pending.Ticket.Id, ct))
            return Result<LoginUserDto>.Unauthorized(ExpiredMessage);

        // Sessions opened without the second factor end here; this removes the used ticket too.
        await sessionStore.StageRevokeAllAsync(pending.User.UserId, null, SessionRevokeReasons.TwoFactorChanged,
            timeProvider.GetUtcNow().UtcDateTime, ct);

        var dto = Describe(pending.User);
        dto.RecoveryCodes = codes;
        if (dto.Roles.Count == 1)
            Start(dto, pending.Ticket.RememberMe);
        else
            dto.LoginTicket = sessions.CreateTicket(pending.User.UserId, pending.Ticket.RememberMe);

        var finished = await FinishAsync(dto, ct);
        if (finished.Success)
            await auditLogger.LogEventAsync(new SecurityAuditEntry(
                SecurityEvents.TwoFactorEnabled, pending.User.UserId, Identifier: pending.User.UserName));
        return finished;
    }

    private async Task<Pending> FindAsync(string loginTicket, CancellationToken ct)
    {
        if (!twoFactor.Enabled || string.IsNullOrEmpty(loginTicket))
            return null;

        var ticket = await sessionStore.FindTicketAsync(
            SessionSecrets.Hash(loginTicket), timeProvider.GetUtcNow().UtcDateTime, ct);
        if (ticket is not { AwaitingSecondFactor: true })
            return null;

        var user = await sessionStore.FindUserAsync(ticket.UserId, ct);
        return user != null && LoginRoles.Offered(user.Roles) is { Count: > 0 } offered
            ? new Pending(ticket, user with { Roles = offered }, await store.FindAsync(user.UserId, ct))
            : null;
    }

    private async Task<(Result<LoginUserDto> Refused, bool Pauses)> RegisterAttemptAsync(Pending pending, CancellationToken ct)
    {
        if (!await store.TryRegisterTicketAttemptAsync(pending.Ticket.Id, options.CurrentValue.AttemptsPerSignIn, ct))
            return (Result<LoginUserDto>.Unauthorized(ExpiredMessage), false);

        var guess = await twoFactor.RegisterGuessAsync(pending.User.UserId, ct);
        return guess.Allowed
            ? (null, guess.Pauses)
            : (Result<LoginUserDto>.Unauthorized(TwoFactorService.BlockedMessage), false);
    }

    private async Task<Result<LoginUserDto>> WrongCodeAsync(SessionUser user, bool pauses, CancellationToken ct)
    {
        await auditLogger.LogAsync(new LoginAuditEntry(
            LoginMethods.Password, LoginOutcomes.WrongSecondFactor, user.UserName, user.UserId), ct);
        if (pauses)
            await auditLogger.LogEventAsync(new SecurityAuditEntry(
                SecurityEvents.AccountPaused, user.UserId, Identifier: user.UserName));
        return Result<LoginUserDto>.Invalid(TwoFactorService.WrongCodeMessage);
    }

    private async Task<string> PasswordHashAsync(long userId, CancellationToken ct)
        => await uow.Users.AsNoTracking().Where(x => x.Id == userId).Select(x => x.Password).FirstOrDefaultAsync(ct);

    private static LoginUserDto Describe(SessionUser user) => new()
    {
        Id = user.UserId,
        UserName = user.UserName,
        FullName = user.FullName,
        Roles = user.Roles
    };

    private void Start(LoginUserDto dto, bool rememberMe)
    {
        var tokens = sessions.Start(dto, dto.Roles[0], rememberMe);
        dto.Token = tokens.Token;
        dto.RefreshToken = tokens.RefreshToken;
        dto.RefreshExpiresInSeconds = tokens.RefreshExpiresInSeconds;
    }

    private async Task<Result<LoginUserDto>> FinishAsync(LoginUserDto dto, CancellationToken ct)
    {
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result<LoginUserDto>.Failed(saved.Message);

        var issued = dto.Token != null;
        Roles? role = issued && Enum.IsDefined(typeof(Roles), dto.Roles[0].Id) ? (Roles)dto.Roles[0].Id : null;
        await auditLogger.LogAsync(new LoginAuditEntry(LoginMethods.Password,
            issued ? LoginOutcomes.Succeeded : LoginOutcomes.RoleSelectionRequired, dto.UserName, dto.Id, role), ct);
        return Result<LoginUserDto>.Ok(dto);
    }
}

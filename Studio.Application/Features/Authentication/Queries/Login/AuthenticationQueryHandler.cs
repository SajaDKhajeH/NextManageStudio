using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Domain.Enums;
using RoleEnum = Studio.Domain.Enums.Roles;

namespace Studio.Application.Features.Authentication.Queries.Login;

public class AuthenticationQueryHandler(
    IStudioUnitOfWork uow,
    IPasswordHasher passwordHasher,
    ITokenIssuer tokenIssuer,
    ILoginAuditLogger auditLogger,
    ILogger<AuthenticationQueryHandler> logger,
    IOptionsMonitor<PlatformOptions> platform)
    : IRequestHandler<LoginQuery, Result<LoginUserDto>>
{
    private const string InvalidCredentials = "نام کاربری یا کلمه عبور اشتباه است!";

    public async Task<Result<LoginUserDto>> Handle(LoginQuery request, CancellationToken cancellationToken)
    {
        if (platform.CurrentValue.Find(request.Username) is { } account)
            return PlatformLogin(account, request.Password);

        var selectedRole = (byte)Domain.Enums.Roles.Unknown;
        if (!string.IsNullOrEmpty(request.SelectedRole))
        {
            if (!Enum.TryParse<Domain.Enums.Roles>(request.SelectedRole, ignoreCase: true, out var parsedRole))
                return await Audit(Result<LoginUserDto>.Invalid("نقش انتخاب‌شده معتبر نیست!"),
                    LoginOutcomes.InvalidRole, request, null, null, cancellationToken);
            selectedRole = (byte)parsedRole;
        }
        var requestedRole = selectedRole == (byte)Domain.Enums.Roles.Unknown ? (RoleEnum?)null : (RoleEnum)selectedRole;

        // Look up by user name only; the password is verified in memory against the stored hash.
        var user = string.IsNullOrEmpty(request.Username)
            ? null
            : await uow.Users
                .AsNoTracking()
                .Where(x => x.UserName == request.Username)
                .Select(x => new
                {
                    x.Id,
                    x.FirstName,
                    x.LastName,
                    x.Password,
                    x.Active,
                    Roles = x.UserRoles
                        .Where(y => y.Active && (selectedRole == 0 || y.RoleId == selectedRole))
                        .Select(r => new LoginUserRoleDto
                        {
                            Id = r.RoleId,
                            Title = r.Role.Title,
                            Name = r.Role.Name,
                            UserRoleId = r.Id
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

        // Always verify (dummy work for unknown users) so response time does not reveal whether the user exists.
        var verification = passwordHasher.Verify(user?.Password, request.Password);
        if (user is null)
            return await Audit(Result<LoginUserDto>.Unauthorized(InvalidCredentials),
                LoginOutcomes.UnknownUser, request, null, requestedRole, cancellationToken);
        if (verification == PasswordVerificationOutcome.Failed)
            return await Audit(Result<LoginUserDto>.Unauthorized(InvalidCredentials),
                LoginOutcomes.WrongPassword, request, user.Id, requestedRole, cancellationToken);

        if (!user.Active)
            return await Audit(Result<LoginUserDto>.Forbidden("حساب کاربری شما غیرفعال شده!"),
                LoginOutcomes.AccountInactive, request, user.Id, requestedRole, cancellationToken);

        if (user.Roles.Count == 0)
            return await Audit(Result<LoginUserDto>.Forbidden("هیچ سمتی برای شما در سیستم تعریف نشده!"),
                LoginOutcomes.NoActiveRole, request, user.Id, requestedRole, cancellationToken);

        if (verification == PasswordVerificationOutcome.SuccessRehashNeeded)
            await UpgradePasswordHashAsync(user.Id, request.Password, cancellationToken);

        var loginUser = new LoginUserDto
        {
            Id = user.Id,
            UserName = request.Username,
            FullName = $"{user.FirstName} {user.LastName}",
            Roles = user.Roles
        };

        // API-01: a token is bound to exactly one role. With several roles the client shows a role selector and logs in
        // again with SelectedRole (the roles above are then narrowed to that one) — Login.aspx redirectPageByRole.
        if (loginUser.Roles.Count == 1)
            loginUser.Token = tokenIssuer.IssueToken(loginUser, loginUser.Roles[0]);

        var issued = loginUser.Token is not null;
        return await Audit(Result<LoginUserDto>.Ok(loginUser),
            issued ? LoginOutcomes.Succeeded : LoginOutcomes.RoleSelectionRequired,
            request, user.Id, issued ? ToRole(loginUser.Roles[0].Id) : requestedRole, cancellationToken);
    }

    /// <summary>
    /// Platform accounts are logged to the server log only: the studio whose domain was used must not see them in its
    /// own login audit.
    /// </summary>
    private Result<LoginUserDto> PlatformLogin(PlatformOptions.Account account, string password)
    {
        // Only a current hash is accepted (not the legacy plaintext fallback of studio users).
        if (passwordHasher.Verify(account.PasswordHash, password) != PasswordVerificationOutcome.Success)
        {
            logger.LogWarning("Failed platform login for {UserName}.", account.UserName);
            return Result<LoginUserDto>.Unauthorized(InvalidCredentials);
        }

        var role = new LoginUserRoleDto
        {
            Name = PlatformOptions.RoleName,
            Title = "مدیر سامانه",
            UserRoleId = PlatformOptions.UserRoleId
        };
        var user = new LoginUserDto
        {
            UserName = account.UserName,
            FullName = account.FullName ?? account.UserName,
            Roles = [role]
        };
        user.Token = tokenIssuer.IssueToken(user, role);
        logger.LogInformation("Platform login: {UserName}.", account.UserName);
        return Result<LoginUserDto>.Ok(user);
    }

    /// <summary>Records the attempt (never throws) and passes the result through unchanged.</summary>
    private async Task<Result<LoginUserDto>> Audit(
        Result<LoginUserDto> result, LoginOutcomes outcome, LoginQuery request, long? userId, RoleEnum? role, CancellationToken ct)
    {
        await auditLogger.LogAsync(new LoginAuditEntry(LoginMethods.Password, outcome, request.Username, userId, role), ct);
        return result;
    }

    private static RoleEnum? ToRole(byte roleId) => Enum.IsDefined(typeof(RoleEnum), roleId) ? (RoleEnum)roleId : null;

    /// <summary>Replaces a legacy (plaintext / outdated) password value with a current hash. Never blocks login.</summary>
    private async Task UpgradePasswordHashAsync(long userId, string password, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await uow.Users.SingleAsync(x => x.Id == userId, cancellationToken);
            entity.Password = passwordHasher.Hash(password);

            var saved = await uow.SaveChangesAsync(cancellationToken);
            if (saved.IsFailure)
                logger.LogWarning("Upgrading the password hash for user {UserId} failed: {Reason}", userId, saved.Message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Upgrading the password hash for user {UserId} failed; it will be retried on next login.", userId);
        }
    }
}

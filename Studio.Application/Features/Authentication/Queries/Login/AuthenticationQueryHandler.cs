using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Application.Features.Authentication.TwoFactor;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;
using RoleEnum = Studio.Domain.Enums.Roles;

namespace Studio.Application.Features.Authentication.Queries.Login;

public class AuthenticationQueryHandler(
    IStudioUnitOfWork uow,
    IPasswordHasher passwordHasher,
    ITokenIssuer tokenIssuer,
    ILoginAuditLogger auditLogger,
    ILogger<AuthenticationQueryHandler> logger,
    IOptionsMonitor<PlatformOptions> platform,
    ILoginThrottleStore throttle,
    ICaptchaStore captchaStore,
    ICurrentTenantService currentTenantService,
    IOptions<LoginThrottleOptions> throttleOptions,
    TimeProvider timeProvider,
    StaffSessionIssuer sessions,
    TwoFactorService twoFactor,
    IOptionsMonitor<TwoFactorOptions> twoFactorOptions,
    IOptions<PasswordChangeOptions> passwordOptions,
    IUserSessionStore sessionStore,
    ITwoFactorCrypto platformTotp = null,
    IOptions<DemoOptions> demo = null)
    : IRequestHandler<LoginQuery, Result<LoginUserDto>>
{
    private const string InvalidCredentials = "نام کاربری یا کلمه عبور اشتباه است!";

    internal const string NoLoginRole = "نقش شما ورود به پنل ندارد. از مدیر مجموعه بخواهید در صورت نیاز نقش دیگری هم به شما بدهد.";

    internal const string ReloadForTwoFactor =
        "برای ورود دومرحله‌ای صفحه را تازه‌سازی کنید (Ctrl+F5) و دوباره وارد شوید.";

    internal const string ReloadForPasswordChange =
        "رمز عبور شما باید تغییر کند. صفحه را تازه‌سازی کنید (Ctrl+F5) و دوباره وارد شوید.";

    public async Task<Result<LoginUserDto>> Handle(LoginQuery request, CancellationToken cancellationToken)
    {
        if (platform.CurrentValue.Find(request.Username) is { } account)
            return await PlatformLoginAsync(account, request, cancellationToken);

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
                    x.UserName,
                    x.Active,
                    x.MustChangePassword,
                    Roles = x.UserRoles
                        .Where(y => y.Active)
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

        var throttled = await CountAttemptAsync(user?.UserName ?? request.Username, request, cancellationToken);
        if (!throttled.Granted)
            return await Audit(Refused(captchaRequired: true),
                LoginOutcomes.Throttled, request, user?.Id, requestedRole, cancellationToken);
        var captchaRequiredNext = throttled.CaptchaRequiredNext;

        // Always verify (dummy work for unknown users) so response time does not reveal whether the user exists.
        var verification = passwordHasher.Verify(user?.Password, request.Password);
        if (user is null)
            return await Audit(Refused(captchaRequiredNext),
                LoginOutcomes.UnknownUser, request, null, requestedRole, cancellationToken);
        if (verification == PasswordVerificationOutcome.Failed)
        {
            var refusal = await Audit(Refused(captchaRequiredNext),
                LoginOutcomes.WrongPassword, request, user.Id, requestedRole, cancellationToken);
            if (throttled.Pauses)
                await auditLogger.LogEventAsync(new SecurityAuditEntry(
                    SecurityEvents.AccountPaused, user.Id, Identifier: user.UserName));
            return refusal;
        }

        // The password was right. Also before the role choice of a multi-role user, whose second call follows.
        await ForgetAttemptsAsync(throttled, cancellationToken);

        if (!user.Active)
            return await Audit(Result<LoginUserDto>.Forbidden("حساب کاربری شما غیرفعال شده!"),
                LoginOutcomes.AccountInactive, request, user.Id, requestedRole, cancellationToken);

        var roles = LoginRoles.Offered(user.Roles, x => x.Id == selectedRole).Where(x => selectedRole == 0 || x.Id == selectedRole).ToList();
        if (roles.Count == 0)
            return await Audit(Result<LoginUserDto>.Forbidden(
                    user.Roles.Count > 0 && !user.Roles.Any(x => LoginRoles.CanOpen(x.Id)) ? NoLoginRole : "هیچ سمتی برای شما در سیستم تعریف نشده!"),
                LoginOutcomes.NoActiveRole, request, user.Id, requestedRole, cancellationToken);

        // AUTH 3: before the second factor and the role choice, so no token or ticket exists for the old password.
        var passwordHash = user.Password;
        // The demo has no password change (DemoOptions): asking for one would lock the account.
        if (passwordOptions.Value.LifecycleEnabled && user.MustChangePassword && demo?.Value.Enabled != true)
        {
            if (!request.PasswordChange)
                return await Audit(Result<LoginUserDto>.Invalid(ReloadForPasswordChange),
                    LoginOutcomes.PasswordChangeRequired, request, user.Id, requestedRole, cancellationToken);
            if (string.IsNullOrEmpty(request.NewPassword))
                return await Audit(Result<LoginUserDto>.Ok(new LoginUserDto { PasswordChangeRequired = true, Roles = [] }),
                    LoginOutcomes.PasswordChangeRequired, request, user.Id, requestedRole, cancellationToken);

            var rejected = PasswordPolicy.Check(request.NewPassword, user.UserName)
                           ?? (request.NewPassword == request.Password ? "رمز جدید باید با رمز فعلی متفاوت باشد" : null);
            if (rejected != null)
                return Result<LoginUserDto>.Invalid(rejected);

            var changed = await ReplacePasswordAsync(user.Id, request.NewPassword, cancellationToken);
            if (!changed.Success)
                return Result<LoginUserDto>.Failed(changed.Message);
            await auditLogger.LogEventAsync(new SecurityAuditEntry(
                SecurityEvents.PasswordChanged, user.Id, Identifier: user.UserName));
            passwordHash = changed.Data;
        }
        else if (verification == PasswordVerificationOutcome.SuccessRehashNeeded)
        {
            await UpgradePasswordHashAsync(user.Id, request.Password, cancellationToken);
        }

        // AUTH 2: decided on all of the user's roles, so choosing a role cannot avoid it.
        var second = await twoFactor.EvaluateAsync(user.Id, passwordHash, request.DeviceToken, cancellationToken);
        if (second.Required && !request.TwoFactor)
            return await Audit(Result<LoginUserDto>.Invalid(ReloadForTwoFactor),
                LoginOutcomes.SecondFactorRequired, request, user.Id, requestedRole, cancellationToken);

        var loginUser = new LoginUserDto
        {
            Id = user.Id,
            UserName = request.Username,
            FullName = $"{user.FirstName} {user.LastName}",
            Roles = roles
        };

        // API-01: a token is bound to exactly one role. With several roles the client shows a role selector and logs in
        // again with SelectedRole (the roles above are then narrowed to that one) — Login.aspx redirectPageByRole.
        // With sessions on, the choice is made with a ticket (SelectRole); repeating the password still works.
        if (sessions.Enabled)
        {
            if (second.Required)
            {
                loginUser.Roles = [];
                loginUser.TwoFactorRequired = true;
                loginUser.TwoFactorSetupRequired = second.SetupRequired;
                loginUser.LoginTicket = sessions.CreateTicket(user.Id, request.RememberMe,
                    awaitingSecondFactor: true, twoFactorOptions.CurrentValue.TicketMinutes);
            }
            else if (loginUser.Roles.Count == 1)
            {
                var tokens = sessions.Start(loginUser, loginUser.Roles[0], request.RememberMe);
                loginUser.Token = tokens.Token;
                loginUser.RefreshToken = tokens.RefreshToken;
                loginUser.RefreshExpiresInSeconds = tokens.RefreshExpiresInSeconds;
            }
            else
            {
                loginUser.LoginTicket = sessions.CreateTicket(user.Id, request.RememberMe);
            }

            var stored = await uow.SaveChangesAsync(cancellationToken);
            if (!stored.Success)
                return Result<LoginUserDto>.Failed(stored.Message);
        }
        else if (loginUser.Roles.Count == 1)
        {
            loginUser.Token = tokenIssuer.IssueToken(loginUser, loginUser.Roles[0]);
        }

        loginUser.TwoFactorGraceDaysLeft = second.GraceDaysLeft;

        var issued = loginUser.Token is not null;
        return await Audit(Result<LoginUserDto>.Ok(loginUser),
            second.Required ? LoginOutcomes.SecondFactorRequired
            : issued ? LoginOutcomes.Succeeded : LoginOutcomes.RoleSelectionRequired,
            request, user.Id, issued ? ToRole(loginUser.Roles[0].Id) : requestedRole, cancellationToken);
    }

    private static Result<LoginUserDto> Refused(bool captchaRequired)
    {
        var result = Result<LoginUserDto>.Unauthorized(InvalidCredentials);
        if (captchaRequired)
            result.Data = new LoginUserDto { CaptchaRequired = true };
        return result;
    }

    /// <param name="Key">Null while the throttle is not enforced.</param>
    /// <param name="Pauses">This attempt used up the limit: when the password is wrong, the name is now paused.</param>
    private readonly record struct Throttle(
        string Key, int TenantId, bool Granted, bool CaptchaRequiredNext, bool Pauses = false);

    /// <summary>
    /// Password guessing (AUTH 0-3). Counted per name, existing or not, and before the password is checked; every
    /// refusal has the same message. An account is counted under its stored name.
    /// </summary>
    private async Task<Throttle> CountAttemptAsync(string userName, LoginQuery request, CancellationToken ct)
    {
        var limits = throttleOptions.Value;
        if (!limits.Enforce || string.IsNullOrEmpty(userName))
            return new Throttle(null, 0, true, false);

        var key = LoginThrottleKey.For(userName);
        var tenantId = currentTenantService.CurrentTenant.TenantId;
        var captchaPassed = request.CaptchaId is { } captchaId && await captchaStore.TryConsumeAsync(
            captchaId, request.CaptchaCode.ToEnglishNumber(), tenantId, DateTime.Now, ct);
        var attempt = await throttle.RegisterAttemptAsync(
            tenantId, key, captchaPassed, limits, timeProvider.GetUtcNow().UtcDateTime, ct);
        var granted = attempt.Status == LoginAttemptStatus.Granted;
        return new Throttle(key, tenantId, granted, attempt.Attempts >= limits.CaptchaAfter,
            granted && attempt.Attempts >= limits.BlockAfter);
    }

    private Task ForgetAttemptsAsync(Throttle counted, CancellationToken ct)
        => counted.Key is null ? Task.CompletedTask : throttle.ResetAsync(counted.TenantId, counted.Key, ct);

    /// <summary>
    /// Platform accounts are logged to the server log only: the studio whose domain was used must not see them in its
    /// own login audit. They are throttled like every other name; otherwise a name that never asks for a captcha
    /// would give itself away.
    /// </summary>
    private async Task<Result<LoginUserDto>> PlatformLoginAsync(
        PlatformOptions.Account account, LoginQuery request, CancellationToken ct)
    {
        var throttled = await CountAttemptAsync(account.UserName, request, ct);
        if (!throttled.Granted)
        {
            logger.LogWarning("Throttled platform login for {UserName}.", account.UserName);
            return Refused(captchaRequired: true);
        }

        // Only a current hash is accepted (not the legacy plaintext fallback of studio users).
        if (passwordHasher.Verify(account.PasswordHash, request.Password) != PasswordVerificationOutcome.Success)
        {
            logger.LogWarning("Failed platform login for {UserName}.", account.UserName);
            return Refused(throttled.CaptchaRequiredNext);
        }

        var secondFactor = !string.IsNullOrWhiteSpace(account.TotpSecret);
        if (secondFactor)
        {
            // The count is kept until the code is right too: otherwise a known password buys unlimited codes.
            if (string.IsNullOrWhiteSpace(request.PlatformCode))
                return Result<LoginUserDto>.Ok(new LoginUserDto { PlatformCodeRequired = true, Roles = [] });
            if (!PlatformTotp.TryUse(platformTotp, account, request.PlatformCode, timeProvider.GetUtcNow().UtcDateTime))
            {
                logger.LogWarning("Wrong second factor for platform login {UserName}.", account.UserName);
                var refused = Result<LoginUserDto>.Unauthorized(TwoFactorService.WrongCodeMessage);
                refused.Data = new LoginUserDto
                {
                    PlatformCodeRequired = true,
                    CaptchaRequired = throttled.CaptchaRequiredNext,
                    Roles = []
                };
                return refused;
            }
        }

        await ForgetAttemptsAsync(throttled, ct);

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
            Roles = [role],
            PlatformMfa = secondFactor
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

    /// <summary>The forced change at sign-in: the new hash, and every earlier session of the user ends.</summary>
    private async Task<Result<string>> ReplacePasswordAsync(long userId, string password, CancellationToken ct)
    {
        var entity = await uow.Users.SingleAsync(x => x.Id == userId, ct);
        entity.Password = passwordHasher.Hash(password);
        entity.MustChangePassword = false;
        await sessionStore.StageRevokeAllAsync(userId, null, SessionRevokeReasons.PasswordChanged,
            timeProvider.GetUtcNow().UtcDateTime, ct);

        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result<string>.Ok(entity.Password) : Result<string>.Failed(saved.Message);
    }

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

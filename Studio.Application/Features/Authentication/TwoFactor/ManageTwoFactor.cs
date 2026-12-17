using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Application.Features.Users.StaffManagement;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Authentication.TwoFactor;

using Roles = Studio.Domain.Enums.Roles; // Features.Roles (namespace) would shadow the enum

public class TwoFactorStatusDto
{
    /// <summary>False while the feature is switched off.</summary>
    public bool Available { get; set; }
    public bool Enabled { get; set; }
    /// <summary>Mandatory for this user: it cannot be turned off.</summary>
    public bool Mandatory { get; set; }
    public int? GraceDaysLeft { get; set; }
    public int RecoveryCodesLeft { get; set; }
}

public sealed record GetTwoFactorStatusQuery : IRequest<Result<TwoFactorStatusDto>>;

/// <param name="Code">Needed when it is already on (moving to a new phone).</param>
public sealed record SetupTwoFactorCommand(string Password, string Code = null) : IRequest<Result<TwoFactorSetupDto>>;

/// <summary>Returns the backup codes.</summary>
public sealed record ConfirmTwoFactorCommand(string Code) : IRequest<Result<List<string>>>;

public sealed record DisableTwoFactorCommand(string Password, string Code) : IRequest<Result>;

public sealed record RegenerateRecoveryCodesCommand(string Password, string Code) : IRequest<Result<List<string>>>;

/// <summary>An Admin turns off another user's second factor (lost phone).</summary>
public sealed record ResetUserTwoFactorCommand(long UserId) : IRequest<Result>;

public sealed class ManageTwoFactorHandler(
    IStudioUnitOfWork uow,
    ITwoFactorStore store,
    IUserSessionStore sessionStore,
    TwoFactorService twoFactor,
    ICurrentUserService currentUser,
    IPasswordHasher passwordHasher,
    IStaffManagementGuard guard,
    TimeProvider timeProvider,
    ILoginAuditLogger audit)
    : IRequestHandler<GetTwoFactorStatusQuery, Result<TwoFactorStatusDto>>,
      IRequestHandler<SetupTwoFactorCommand, Result<TwoFactorSetupDto>>,
      IRequestHandler<ConfirmTwoFactorCommand, Result<List<string>>>,
      IRequestHandler<DisableTwoFactorCommand, Result>,
      IRequestHandler<RegenerateRecoveryCodesCommand, Result<List<string>>>,
      IRequestHandler<ResetUserTwoFactorCommand, Result>
{
    private const string Unavailable = "ورود دومرحله‌ای فعال نیست";
    private const string WrongPassword = "رمز عبور فعلی درست نیست";

    private long UserId => currentUser.UserId;

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<TwoFactorStatusDto>> Handle(GetTwoFactorStatusQuery request, CancellationToken ct)
    {
        if (!twoFactor.Enabled)
            return Result<TwoFactorStatusDto>.Ok(new TwoFactorStatusDto());

        var row = await store.FindAsync(UserId, ct);
        var mandatory = await IsMandatoryAsync(ct);
        var status = new TwoFactorStatusDto { Available = true, Enabled = row?.Secret != null, Mandatory = mandatory };
        if (status.Enabled)
            status.RecoveryCodesLeft = await store.CountRecoveryCodesAsync(UserId, ct);
        // Not in a support session: looking must not start the person's countdown.
        else if (mandatory && currentUser.ImpersonatorUserName == null)
        {
            // Starts the grace period for someone who was already signed in when the feature was switched on.
            var demand = await twoFactor.EvaluateAsync(UserId, null, null, ct);
            status.GraceDaysLeft = demand.GraceDaysLeft ?? 0;
            var saved = await uow.SaveChangesAsync(ct);
            if (!saved.Success)
                return Result<TwoFactorStatusDto>.Failed(saved.Message);
        }

        return Result<TwoFactorStatusDto>.Ok(status);
    }

    public async Task<Result<TwoFactorSetupDto>> Handle(SetupTwoFactorCommand request, CancellationToken ct)
    {
        if (!twoFactor.Enabled)
            return Result<TwoFactorSetupDto>.Forbidden(Unavailable);

        var row = await store.FindAsync(UserId, ct);
        var (userName, proof) = await ProveAsync(request.Password, row?.Secret != null, request.Code, row, ct);
        if (!proof.Success)
            return proof.Failed<TwoFactorSetupDto>();

        var setup = await twoFactor.BeginSetupAsync(UserId, userName, ct);
        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result<TwoFactorSetupDto>.Ok(setup) : Result<TwoFactorSetupDto>.Failed(saved.Message);
    }

    public async Task<Result<List<string>>> Handle(ConfirmTwoFactorCommand request, CancellationToken ct)
    {
        if (!twoFactor.Enabled)
            return Result<List<string>>.Forbidden(Unavailable);
        var guess = await twoFactor.RegisterGuessAsync(UserId, ct);
        if (!guess.Allowed)
            return Result<List<string>>.Forbidden(TwoFactorService.BlockedMessage);

        var codes = await twoFactor.TryConfirmSetupAsync(await store.FindAsync(UserId, ct), request.Code, ct);
        if (codes == null)
        {
            await LogIfPausedAsync(guess);
            return Result<List<string>>.Invalid(TwoFactorService.WrongCodeMessage);
        }

        await twoFactor.ForgetGuessesAsync(UserId, ct);
        await sessionStore.StageRevokeAllAsync(
            UserId, currentUser.SessionId, SessionRevokeReasons.TwoFactorChanged, UtcNow, ct);
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result<List<string>>.Failed(saved.Message);

        await LogAsync(SecurityEvents.TwoFactorEnabled);
        return Result<List<string>>.Ok(codes);
    }

    public async Task<Result> Handle(DisableTwoFactorCommand request, CancellationToken ct)
    {
        if (!twoFactor.Enabled)
            return Result.Forbidden(Unavailable);
        if (await IsMandatoryAsync(ct))
            return Result.Forbidden("ورود دومرحله‌ای برای مدیر سیستم الزامی است و غیرفعال نمی‌شود");

        var row = await store.FindAsync(UserId, ct);
        var (_, proof) = await ProveAsync(request.Password, needsCode: true, request.Code, row, ct);
        if (!proof.Success)
            return proof;

        await twoFactor.StageRemoveAsync(UserId, ct);
        var saved = await uow.SaveChangesAsync(ct);
        if (saved.Success)
            await LogAsync(SecurityEvents.TwoFactorDisabled);
        return saved;
    }

    public async Task<Result<List<string>>> Handle(RegenerateRecoveryCodesCommand request, CancellationToken ct)
    {
        if (!twoFactor.Enabled)
            return Result<List<string>>.Forbidden(Unavailable);

        var row = await store.FindAsync(UserId, ct);
        var (_, proof) = await ProveAsync(request.Password, needsCode: true, request.Code, row, ct);
        if (!proof.Success)
            return proof.Failed<List<string>>();

        var codes = await twoFactor.StageNewRecoveryCodesAsync(UserId, ct);
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result<List<string>>.Failed(saved.Message);

        await LogAsync(SecurityEvents.RecoveryCodesRegenerated);
        return Result<List<string>>.Ok(codes);
    }

    public async Task<Result> Handle(ResetUserTwoFactorCommand request, CancellationToken ct)
    {
        if (!twoFactor.Enabled)
            return Result.Forbidden(Unavailable);
        if (currentUser.Role != Roles.Admin)
            return Result.Forbidden("فقط مدیر سیستم می‌تواند ورود دومرحله‌ای دیگران را بازنشانی کند");

        var allowed = await guard.CanManageUserAsync(request.UserId, allowSelf: false, ct);
        if (!allowed.Success)
            return allowed;

        await twoFactor.StageRemoveAsync(request.UserId, ct);
        await sessionStore.StageRevokeAllAsync(
            request.UserId, null, SessionRevokeReasons.TwoFactorChanged, UtcNow, ct);
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return saved;

        await audit.LogEventAsync(new SecurityAuditEntry(SecurityEvents.TwoFactorResetByAdmin, request.UserId, UserId));
        return Result.Ok("ورود دومرحله‌ای این کاربر غیرفعال شد");
    }

    private Task LogAsync(SecurityEvents securityEvent)
        => audit.LogEventAsync(new SecurityAuditEntry(securityEvent, UserId));

    private Task LogIfPausedAsync(SecondFactorGuess guess)
        => guess.Pauses ? LogAsync(SecurityEvents.AccountPaused) : Task.CompletedTask;

    private Task<bool> IsMandatoryAsync(CancellationToken ct)
        => store.HoldsActiveRoleAsync(UserId, (byte)Roles.Admin, ct);

    /// <summary>A stolen session must not be enough: the password (and the code, once on) is asked again.</summary>
    private async Task<(string UserName, Result Proof)> ProveAsync(
        string password, bool needsCode, string code, UserTwoFactor row, CancellationToken ct)
    {
        var guess = await twoFactor.RegisterGuessAsync(UserId, ct);
        if (!guess.Allowed)
            return (null, Result.Forbidden(TwoFactorService.BlockedMessage));

        var user = await uow.Users.AsNoTracking()
            .Where(x => x.Id == UserId)
            .Select(x => new { x.UserName, x.Password })
            .FirstOrDefaultAsync(ct);
        if (user == null || passwordHasher.Verify(user.Password, password) == PasswordVerificationOutcome.Failed)
        {
            await LogIfPausedAsync(guess);
            return (null, Result.Invalid(WrongPassword));
        }
        if (needsCode && !await twoFactor.TryUseCodeAsync(row, code, ct))
        {
            await LogIfPausedAsync(guess);
            return (null, Result.Invalid(TwoFactorService.WrongCodeMessage));
        }

        await twoFactor.ForgetGuessesAsync(UserId, ct);
        return (user.UserName, Result.Ok());
    }
}

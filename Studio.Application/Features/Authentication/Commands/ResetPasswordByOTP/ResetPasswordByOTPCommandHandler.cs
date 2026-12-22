using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Authentication.Commands.ResetPasswordByOTP;

/// <summary>
/// Staff password recovery, step 2 (Login.aspx "forgot password"). The code is checked exactly like the customer
/// <c>VerifyOTP</c>: every attempt and the redemption are single conditional UPDATEs (<see cref="IOtpChallengeStore"/>),
/// so parallel guesses cannot exceed <see cref="OtpPolicy.MaxVerifyAttempts"/> and a code works once. Every failure has
/// the same answer, so the endpoint cannot be used to tell which numbers are staff.
/// On success the password is replaced by a random <see cref="TemporaryPassword"/> (PBKDF2-hashed) which is sent by SMS
/// together with the user name; if the SMS fails, the previous password is restored.
/// The SMS text holds a password, so it is <b>not</b> stored as a notification row.
/// <para>
/// With <see cref="PasswordChangeOptions.LifecycleEnabled"/> (AUTH 3) there is no temporary password: the request
/// carries the new one, nothing is sent and nobody is signed in, so a second factor is still asked for.
/// </para>
/// </summary>
public class ResetPasswordByOTPCommandHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow,
    IOtpChallengeStore otpStore,
    IPasswordHasher passwordHasher,
    ISmsSender smsSender,
    IOptions<OtpDeliveryOptions> otpDelivery,
    ILogger<ResetPasswordByOTPCommandHandler> logger,
    IUserSessionStore sessions,
    TimeProvider timeProvider,
    IOptions<PasswordChangeOptions> passwordOptions,
    ILoginThrottleStore throttle,
    ILoginAuditLogger audit,
    IOptions<DemoOptions> demo)
    : IRequestHandler<ResetPasswordByOTPCommand, Result>
{
    internal const string InvalidCodeMessage = "کد تأیید نامعتبر یا منقضی شده است. در صورت نیاز کد جدید درخواست کنید.";
    internal const string SentMessage = "رمز موقت برای شما پیامک شد. پس از ورود، رمز عبور خود را تغییر دهید.";

    internal const string ReloadForNewPassword =
        "برای بازیابی رمز صفحه را تازه‌سازی کنید (Ctrl+F5) و دوباره تلاش کنید.";
    internal const string PasswordSetMessage = "رمز عبور جدید ذخیره شد. اکنون با آن وارد شوید.";

    public async Task<Result> Handle(ResetPasswordByOTPCommand request, CancellationToken ct)
    {
        if (demo.Value.Enabled)
            return Result.Forbidden(DemoOptions.RefusedMessage);

        var choosesPassword = passwordOptions.Value.LifecycleEnabled;
        if (choosesPassword)
        {
            // Both before the code is looked at: neither costs an attempt, and neither says who owns the number.
            if (string.IsNullOrEmpty(request.NewPassword))
                return Result.Invalid(ReloadForNewPassword);
            if (PasswordPolicy.Check(request.NewPassword, userName: null) is { } weak)
                return Result.Invalid(weak);
        }

        var mobile = request.Mobile.NormalizeMobile();
        if (!int.TryParse(request.Code?.Trim(), out var code))
            return Result.Invalid(InvalidCodeMessage);

        var staff = await StaffByMobile.FindAsync(uow, mobile, ct);
        if (staff == null)
            return Result.Invalid(InvalidCodeMessage);
        var tenantId = staff.TenantId;
        var userId = staff.UserId;

        var otp = await uow.Notifications
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.PersonId == userId && x.OTPCode != null)
            .OrderByDescending(x => x.Id)
            .Select(x => new { x.Id, x.SentTime, x.Canceled, x.OTPCode, x.OTPVerifyAttempts })
            .FirstOrDefaultAsync(ct);
        if (otp?.SentTime == null
            || otp.Canceled
            || (DateTime.Now - otp.SentTime.Value).TotalSeconds > OtpPolicy.LifetimeSeconds)
        {
            return Result.Invalid(InvalidCodeMessage);
        }
        if (otp.OTPVerifyAttempts >= OtpPolicy.MaxVerifyAttempts
            || !await otpStore.TryRegisterAttemptAsync(tenantId, otp.Id, OtpPolicy.MaxVerifyAttempts, ct))
        {
            return Result.Invalid(InvalidCodeMessage);
        }
        if (otp.OTPCode.Value != code)
            return Result.Invalid(InvalidCodeMessage);
        // Only the holder of the code learns this, and the code stays usable for another password.
        if (choosesPassword && PasswordPolicy.Check(request.NewPassword, staff.UserName) is { } rejected)
            return Result.Invalid(rejected);
        if (!await otpStore.TryConsumeAsync(tenantId, otp.Id, userId, DateTime.Now, ct))
            return Result.Invalid(InvalidCodeMessage);

        var user = await uow.Users.SingleOrDefaultAsync(x => x.Id == userId, ct);
        if (user == null || !user.Active)
            return Result.Invalid(InvalidCodeMessage);

        var previousHash = user.Password;
        var previousMustChange = user.MustChangePassword;
        var temporaryPassword = choosesPassword ? null : TemporaryPassword.New();
        user.Password = passwordHasher.Hash(temporaryPassword ?? request.NewPassword);
        user.MustChangePassword = !choosesPassword;
        await sessions.StageRevokeAllAsync(userId, null, SessionRevokeReasons.PasswordChanged,
            timeProvider.GetUtcNow().UtcDateTime, ct);
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result.Failed(saved.Message);

        if (choosesPassword)
        {
            // Someone who was paused for guessing can sign in with the new password right away.
            await throttle.ResetAsync(tenantId, LoginThrottleKey.For(user.UserName), ct);
            logger.LogInformation("Password of user {UserId} in tenant {TenantId} was changed by SMS recovery", userId, tenantId);
            await audit.LogEventAsync(new SecurityAuditEntry(SecurityEvents.PasswordResetBySms, userId, Identifier: user.UserName));
            return Result.Ok(PasswordSetMessage);
        }

        var tenantName = currentTenantService.CurrentTenant.TenantName;
        var text = $"رمز موقت ورود به سامانه {tenantName}{Environment.NewLine}"
                 + $"نام کاربری: {user.UserName}{Environment.NewLine}"
                 + $"رمز موقت: {temporaryPassword}{Environment.NewLine}"
                 + "پس از ورود، رمز عبور خود را تغییر دهید.";

        // SEC-D04: Development-only switch (validated at startup).
        var isDebug = otpDelivery.Value.ReturnCodeInResponse;
        if (isDebug)
        {
            await audit.LogEventAsync(new SecurityAuditEntry(SecurityEvents.PasswordResetBySms, userId, Identifier: user.UserName));
            return Result.Ok($"رمز موقت برای حالت دیباگ : {temporaryPassword}");
        }

        var sent = await smsSender.SendSmsOTPAsync(tenantId, mobile, text, ct);
        if (!sent.Success)
        {
            // The user never received the new password: put the old one back so the account stays usable.
            user.Password = previousHash;
            user.MustChangePassword = previousMustChange;
            var restored = await uow.SaveChangesAsync(ct);
            if (!restored.Success)
                logger.LogError("Restoring the password of user {UserId} after a failed recovery SMS failed: {Reason}", userId, restored.Message);
            return Result.Failed("ارسال پیامک رمز موقت انجام نشد. لطفاً دوباره تلاش کنید.");
        }

        logger.LogInformation("Password of user {UserId} in tenant {TenantId} was reset by SMS recovery", userId, tenantId);
        await audit.LogEventAsync(new SecurityAuditEntry(SecurityEvents.PasswordResetBySms, userId, Identifier: user.UserName));
        return Result.Ok(SentMessage);
    }
}

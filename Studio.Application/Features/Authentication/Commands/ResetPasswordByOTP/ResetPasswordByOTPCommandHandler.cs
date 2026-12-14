using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Sessions;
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
    TimeProvider timeProvider)
    : IRequestHandler<ResetPasswordByOTPCommand, Result>
{
    internal const string InvalidCodeMessage = "کد تأیید نامعتبر یا منقضی شده است. در صورت نیاز کد جدید درخواست کنید.";
    internal const string SentMessage = "رمز موقت برای شما پیامک شد. پس از ورود، رمز عبور خود را تغییر دهید.";

    public async Task<Result> Handle(ResetPasswordByOTPCommand request, CancellationToken ct)
    {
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
        if (otp.OTPCode.Value != code
            || !await otpStore.TryConsumeAsync(tenantId, otp.Id, userId, DateTime.Now, ct))
        {
            return Result.Invalid(InvalidCodeMessage);
        }

        var user = await uow.Users.SingleOrDefaultAsync(x => x.Id == userId, ct);
        if (user == null || !user.Active)
            return Result.Invalid(InvalidCodeMessage);

        var previousHash = user.Password;
        var temporaryPassword = TemporaryPassword.New();
        user.Password = passwordHasher.Hash(temporaryPassword);
        await sessions.StageRevokeAllAsync(userId, null, SessionRevokeReasons.PasswordChanged,
            timeProvider.GetUtcNow().UtcDateTime, ct);
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result.Failed(saved.Message);

        var tenantName = currentTenantService.CurrentTenant.TenantName;
        var text = $"رمز موقت ورود به سامانه {tenantName}{Environment.NewLine}"
                 + $"نام کاربری: {user.UserName}{Environment.NewLine}"
                 + $"رمز موقت: {temporaryPassword}{Environment.NewLine}"
                 + "پس از ورود، رمز عبور خود را تغییر دهید.";

        // SEC-D04: Development-only switch (validated at startup).
        var isDebug = otpDelivery.Value.ReturnCodeInResponse;
        if (isDebug)
            return Result.Ok($"رمز موقت برای حالت دیباگ : {temporaryPassword}");

        var sent = await smsSender.SendSmsOTPAsync(tenantId, mobile, text, ct);
        if (!sent.Success)
        {
            // The user never received the new password: put the old one back so the account stays usable.
            user.Password = previousHash;
            var restored = await uow.SaveChangesAsync(ct);
            if (!restored.Success)
                logger.LogError("Restoring the password of user {UserId} after a failed recovery SMS failed: {Reason}", userId, restored.Message);
            return Result.Failed("ارسال پیامک رمز موقت انجام نشد. لطفاً دوباره تلاش کنید.");
        }

        logger.LogInformation("Password of user {UserId} in tenant {TenantId} was reset by SMS recovery", userId, tenantId);
        return Result.Ok(SentMessage);
    }
}

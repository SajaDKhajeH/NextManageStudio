using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Authentication.Commands.SendResetPasswordOTP;

/// <summary>
/// Staff password recovery, step 1 (Login.aspx "forgot password"). Same hardening as <c>SendCustomerOTP</c>:
/// <list type="number">
/// <item>The per-mobile throttle (<see cref="OtpSendRateLimiter"/>) applies to every requested number, registered or
/// not, and shares its budget with the customer OTP.</item>
/// <item>The answer does not reveal whether the number belongs to a staff user: unknown, inactive or ambiguous numbers
/// get the same success message, only without an SMS.</item>
/// </list>
/// The code is stored as an OTP notification of the user (6 digits, <see cref="OtpPolicy"/> lifetime and attempt cap)
/// and redeemed by <c>ResetPasswordByOTP</c>.
/// </summary>
public class SendResetPasswordOTPCommandHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow,
    ISmsSender smsSender,
    IOptions<OtpDeliveryOptions> otpDelivery,
    IOptions<DemoOptions> demo)
    : IRequestHandler<SendResetPasswordOTPCommand, Result>
{
    internal const string GenericSentMessage = "در صورت ثبت بودن این شماره، کد تأیید برای آن پیامک شد";

    public async Task<Result> Handle(SendResetPasswordOTPCommand request, CancellationToken ct)
    {
        if (demo.Value.Enabled)
            return Result.Forbidden(DemoOptions.RefusedMessage);

        var tenant = currentTenantService.CurrentTenant;
        var mobile = request.Mobile.NormalizeMobile();
        if (mobile == null)
            return Result.Invalid("لطفا شماره موبایل معتبر وارد کنید");

        var now = DateTime.Now;

        var (rateLimitSave, refusal) = await OtpSendRateLimiter.ApplyAsync(uow, tenant.TenantId, mobile, request.IpAddress, now, ct);
        if (!rateLimitSave.Success)
            return Result.Failed(rateLimitSave.Message);
        if (refusal != null)
            return Result.Invalid(refusal);

        var staff = await StaffByMobile.FindAsync(uow, mobile, ct);
        if (staff == null)
            return Result.Ok(GenericSentMessage);

        var otpCode = OtpPolicy.NewCode();
        var text = $"کد بازیابی رمز عبور سامانه {tenant.TenantName}:{Environment.NewLine}{otpCode}{Environment.NewLine}این کد را در اختیار دیگران قرار ندهید.";
        var notification = Domain.Entities.Notification.ForOTP(staff.TenantId, mobile, text, staff.UserId, otpCode);
        uow.Notifications.Add(notification);
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result.Failed(saved.Message);

        // SEC-D04: Development-only switch (validated at startup).
        var isDebug = otpDelivery.Value.ReturnCodeInResponse;
        var sent = isDebug
            ? Result<SendSmsResult>.Ok(new SendSmsResult { Cost = 0, MessageId = Guid.NewGuid().ToString() })
            : await smsSender.SendSmsOTPAsync(staff.TenantId, mobile, text, ct);
        if (!sent.Success)
        {
            notification.SetFailed(sent.Message);
            await uow.SaveChangesAsync(ct);
            return Result.Failed(sent.Message);
        }

        notification.SetSuccess(sent.Data.MessageId, sent.Data.Cost);
        saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result.Failed(saved.Message);

        return Result.Ok(isDebug ? $"کد تأیید برای حالت دیباگ : {otpCode}" : GenericSentMessage);
    }
}

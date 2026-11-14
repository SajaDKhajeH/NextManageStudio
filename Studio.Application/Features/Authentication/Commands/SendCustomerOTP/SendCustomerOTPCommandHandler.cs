using Studio.Application.Common.Interfaces;
using Microsoft.Extensions.Options;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Authentication.Commands.SendCustomerOTP;

/// <summary>
/// Sends a login OTP to a customer's mobile. SEC-A05 hardening:
/// <list type="number">
/// <item>The captcha is consumed atomically before anything else — one attempt per captcha, right or wrong.</item>
/// <item>The per-mobile rate limit applies to <b>every</b> requested number (registered or not), is serialized per
/// tenant + mobile with an application lock, and its decision is committed even when it refuses.</item>
/// <item>The answer does not reveal whether the number belongs to a customer: unregistered numbers get the same
/// success message, only without an SMS.</item>
/// </list>
/// </summary>
public class SendCustomerOTPCommandHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow,
    ICaptchaStore captchaStore,
    ISmsSender _smsSender,
    IOptions<OtpDeliveryOptions> otpDelivery)
    : IRequestHandler<SendCustomerOTPCommand, Result>
{
    internal const string GenericSentMessage = "در صورت ثبت بودن این شماره، کد تأیید برای آن پیامک شد";
    internal const string InvalidCaptchaMessage = "کد امنیتی نامعتبر یا منقضی شده است. لطفاً کد امنیتی جدید دریافت کنید.";

    public async Task<Result> Handle(SendCustomerOTPCommand request, CancellationToken ct)
    {
        var tenant = currentTenantService.CurrentTenant;
        var mobile = request.MobileNumber.NormalizeMobile();
        if (mobile == null)
            return Result.Invalid("لطفا شماره موبایل معتبر وارد کنید");

        var now = DateTime.Now;

        // Step 1: captcha — consumed first and atomically.
        if (!await captchaStore.TryConsumeAsync(request.CaptchaId, request.CaptchaCode, tenant.TenantId, now, ct))
            return Result.Invalid(InvalidCaptchaMessage);

        // Step 2: rate limit for this number, serialized and committed even when it refuses.
        string refusal = null;
        var rateLimitSave = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"otp-send:{tenant.TenantId}:{mobile}", tct);
            refusal = await ApplyRateLimitAsync(tenant.TenantId, mobile, request.IpAddress, now, tct);
            return await uow.SaveChangesAsync(tct);
        }, ct);
        if (!rateLimitSave.Success)
            return Result.Failed(rateLimitSave.Message);
        if (refusal != null)
            return Result.Invalid(refusal);

        // Step 3: only registered customers get an SMS — the answer is the same either way.
        var customer = await CustomerByMobile.FindAsync(uow, mobile, ct);
        if (customer == null)
            return Result.Ok(GenericSentMessage);

        // Step 4: generate and send the OTP.
        var otpCode = OtpPolicy.NewCode(); // SEC-A02: 6 digits, cryptographically random
        string text = $"رمز یکبار مصرف برای ورود به سامانه {tenant.TenantName}:{Environment.NewLine}{otpCode}";
        var notification = Domain.Entities.Notification.ForOTP(customer.TenantId, mobile, text, customer.PersonId, otpCode);
        uow.Notifications.Add(notification);
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result.Failed(result.Message);

        Result<SendSmsResult> res;
        // SEC-D04: Development-only switch (validated at startup), never a property of the tenant's domain.
        bool isDebug = otpDelivery.Value.ReturnCodeInResponse;
        if (isDebug)
        {
            res = new Result<SendSmsResult>
            {
                Success = true,
                Data = new SendSmsResult()
                {
                    Cost = 110,
                    MessageId = Guid.NewGuid().ToString()
                }
            };
        }
        else
        {
            res = await _smsSender.SendSmsOTPAsync(customer.TenantId, mobile, text, ct);
        }
        if (!res.Success)
        {
            notification.SetFailed(res.Message);
            await uow.SaveChangesAsync(ct);
            return Result.Failed(res.Message);
        }

        notification.SetSuccess(res.Data.MessageId, res.Data.Cost);

        result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok(isDebug ? $"کد تأیید برای حالت دیباگ : {otpCode}" : GenericSentMessage);
    }

    /// <summary>
    /// Sessions of 2 hours: waits of 30 / 60 / 90 seconds between requests, then a 2-hour block on the 4th request.
    /// Returns the refusal message, or <c>null</c> when the request may proceed. The row change is saved by the caller.
    /// </summary>
    private async Task<string> ApplyRateLimitAsync(int tenantId, string mobile, string ipAddress, DateTime now, CancellationToken ct)
    {
        // OTPRateLimit has no tenant filter (DOM-01): scope explicitly.
        var rateLimit = await uow.OTPRateLimits
            .Where(x => x.TenantId == tenantId && x.MobileNumber == mobile)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync(ct);

        if (rateLimit?.BlockedUntil is { } blockedUntil && blockedUntil > now)
        {
            var remainingMinutes = Math.Max(1, (int)Math.Ceiling((blockedUntil - now).TotalMinutes));
            return $"شما به مدت {remainingMinutes} دقیقه از درخواست کد جدید محروم شده‌اید. لطفاً بعداً تلاش کنید.";
        }

        if (rateLimit != null && rateLimit.NextAllowedRequestTime > now)
        {
            var remainingSeconds = Math.Max(1, (int)Math.Ceiling((rateLimit.NextAllowedRequestTime - now).TotalSeconds));
            return $"لطفاً {remainingSeconds} ثانیه صبر کنید و سپس درخواست مجدد دهید.";
        }

        var sameSession = rateLimit != null && (now - rateLimit.SessionStartTime).TotalHours < 2;
        if (!sameSession)
        {
            uow.OTPRateLimits.Add(new Domain.Entities.OTPRateLimit
            {
                MobileNumber = mobile,
                AttemptCount = 1,
                NextAllowedRequestTime = now.AddSeconds(30),
                IpAddress = ipAddress,
                LastRequestTime = now,
                SessionStartTime = now,
                TenantId = tenantId,
                CreationTime = now
            });
            return null;
        }

        var attemptCount = rateLimit.AttemptCount + 1;
        var shouldBlock = attemptCount >= 4;
        rateLimit.AttemptCount = attemptCount;
        rateLimit.LastRequestTime = now;
        rateLimit.NextAllowedRequestTime = shouldBlock ? now : now.AddSeconds(attemptCount == 2 ? 60 : 90);
        rateLimit.BlockedUntil = shouldBlock ? now.AddHours(2) : null;
        rateLimit.IpAddress = ipAddress;
        rateLimit.ModifiedTime = now;

        return shouldBlock
            ? "شما بیش از حد مجاز درخواست کد ارسال کرده‌اید. به مدت 2 ساعت از درخواست کد جدید محروم شده‌اید."
            : null;
    }
}

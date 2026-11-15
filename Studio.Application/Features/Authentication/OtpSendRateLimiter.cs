namespace Studio.Application.Features.Authentication;

/// <summary>
/// Per-mobile throttle for every SMS code the authentication endpoints send (customer login OTP and staff password
/// recovery) — one budget per tenant + mobile, so switching endpoints does not reset it (SEC-A05).
/// </summary>
public static class OtpSendRateLimiter
{
    /// <summary>
    /// Applies the throttle under an application lock inside a transaction and commits the decision even when it refuses.
    /// Returns <c>(saveResult, refusal)</c>: <c>refusal</c> is the message to show, or <c>null</c> when sending may proceed.
    /// </summary>
    public static async Task<(Result Save, string Refusal)> ApplyAsync(
        IStudioUnitOfWork uow, int tenantId, string mobile, string ipAddress, DateTime now, CancellationToken ct)
    {
        string refusal = null;
        var save = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"otp-send:{tenantId}:{mobile}", tct);
            refusal = await DecideAsync(uow, tenantId, mobile, ipAddress, now, tct);
            return await uow.SaveChangesAsync(tct);
        }, ct);
        return (save, refusal);
    }

    /// <summary>
    /// Sessions of 2 hours: waits of 30 / 60 / 90 seconds between requests, then a 2-hour block on the 4th request.
    /// Returns the refusal message, or <c>null</c> when the request may proceed. The row change is saved by the caller.
    /// </summary>
    private static async Task<string> DecideAsync(
        IStudioUnitOfWork uow, int tenantId, string mobile, string ipAddress, DateTime now, CancellationToken ct)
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

using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Authentication.Commands.SendCustomerOTP;

public class SendCustomerOTPCommandHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow,
    ISmsSender _smsSender)
    : IRequestHandler<SendCustomerOTPCommand, Result>
{
    private static Random rnd = new Random();
    public async Task<Result> Handle(SendCustomerOTPCommand request, CancellationToken ct)
    {
        // Step 1: Validate Captcha
        var authKey = await uow.AuthKeys
            .Where(x => x.Id == request.CaptchaId)
            .FirstOrDefaultAsync(ct);

        if (authKey == null)
            return Result.Failed("کد امنیتی نامعتبر است");

        if (authKey.ExpirationTime < DateTime.Now)
            return Result.Failed("کد امنیتی منقضی شده است");

        if (authKey.Authenticated)
            return Result.Failed("کد امنیتی قبلاً استفاده شده است");

        if (authKey.Key != request.CaptchaCode)
            return Result.Failed("کد امنیتی را اشتباه وارد کرده‌اید");

        // Mark captcha as authenticated
        authKey.Authenticated = true;
        authKey.AuthenticatedTime = DateTime.Now;

        // Step 2: Check OTP Rate Limiting
        var rateLimit = await uow.OTPRateLimits
            .Where(x => x.MobileNumber == request.MobileNumber)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync(ct);

        DateTime now = DateTime.Now;

        // Check if user is blocked
        if (rateLimit != null && rateLimit.BlockedUntil.HasValue && rateLimit.BlockedUntil.Value > now)
        {
            var remainingMinutes = (int)(rateLimit.BlockedUntil.Value - now).TotalMinutes;
            return Result.Failed($"شما به مدت {remainingMinutes} دقیقه از درخواست کد جدید محروم شده‌اید. لطفاً بعداً تلاش کنید.");
        }

        // Check if user needs to wait before next request
        if (rateLimit != null && rateLimit.NextAllowedRequestTime > now)
        {
            var remainingSeconds = (int)(rateLimit.NextAllowedRequestTime - now).TotalSeconds;
            return Result.Failed($"لطفاً {remainingSeconds} ثانیه صبر کنید و سپس درخواست مجدد دهید.");
        }

        // Determine wait time and update rate limit
        int waitTimeSeconds = 30; // Default for first request
        int attemptCount = 1;
        bool shouldBlock = false;

        if (rateLimit != null && (now - rateLimit.SessionStartTime).TotalHours < 2)
        {
            attemptCount = rateLimit.AttemptCount + 1;
            waitTimeSeconds = attemptCount switch
            {
                2 => 60,
                3 => 90,
                >= 4 => 0 // Will be blocked
            };
            shouldBlock = attemptCount >= 4;
        }

        // Step 3: Validate mobile number exists
        var father = await uow.Families
                .Where(x => x.Father.Mobile == request.MobileNumber)
                .Select(x => new
                {
                    x.FatherId,
                    x.TenantId
                }).FirstOrDefaultAsync(ct);

        int tenantId = 0;
        long personId = 0;
        if (father == null)
        {
            var mother = await uow.Families
                .Where(x => x.Mother.Mobile == request.MobileNumber)
                .Select(x => new
                {
                    x.MotherId,
                    x.TenantId
                }).FirstOrDefaultAsync(ct);

            if (mother != null)
            {
                tenantId = mother.TenantId;
                personId = mother.MotherId ?? 0;
            }
        }
        else
        {
            tenantId = father.TenantId;
            personId = father.FatherId ?? 0;
        }

        if (tenantId == 0)
        {
            return Result.Failed("شماره موبایل شما در سیستم ثبت نشده!");
        }

        // Step 4: Update or create rate limit record
        if (rateLimit == null || (now - rateLimit.SessionStartTime).TotalHours >= 2)
        {
            // Create new session
            rateLimit = new Domain.Entities.OTPRateLimit
            {
                MobileNumber = request.MobileNumber,
                AttemptCount = 1,
                NextAllowedRequestTime = now.AddSeconds(waitTimeSeconds),
                IpAddress = request.IpAddress,
                LastRequestTime = now,
                SessionStartTime = now,
                TenantId = tenantId,
                CreationTime = now
            };
            uow.OTPRateLimits.Add(rateLimit);
        }
        else
        {
            // Update existing session
            rateLimit.AttemptCount = attemptCount;
            rateLimit.LastRequestTime = now;
            rateLimit.NextAllowedRequestTime = shouldBlock ? now : now.AddSeconds(waitTimeSeconds);
            rateLimit.BlockedUntil = shouldBlock ? now.AddHours(2) : null;
            rateLimit.IpAddress = request.IpAddress;
            rateLimit.ModifiedTime = now;
        }

        // Block user if they've exceeded attempts
        if (shouldBlock)
        {
            await uow.SaveChangesAsync(ct);
            return Result.Failed("شما بیش از حد مجاز درخواست کد ارسال کرده‌اید. به مدت 2 ساعت از درخواست کد جدید محروم شده‌اید.");
        }

        // Step 5: Generate and send OTP
        var otpCode = rnd.Next(1001, 9999);
        string tenantName = currentTenantService.CurrentTenant.TenantName;
        string text = $"رمز یکبار مصرف برای ورود به سامانه {tenantName}:{Environment.NewLine}{otpCode}";
        var notification = Domain.Entities.Notification.ForOTP
            (
                tenantId,
                request.MobileNumber,
                text,
                personId,
                otpCode
            );
        uow.Notifications.Add(notification);
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result.Failed(result.Message);

        Result<SendSmsResult> res;
        bool isDebug = currentTenantService.CurrentTenant.IsDemo;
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
            res = await _smsSender.SendSmsOTPAsync(tenantId, request.MobileNumber, text, ct);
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

        string message;
        if (isDebug)
        {
            message = $"کد تأیید برای حالت دیباگ : {otpCode}";
        }
        else
        {
            message = "کد تأیید با موفقیت ارسال شد";
        }
        return Result.Ok(message);
    }
}

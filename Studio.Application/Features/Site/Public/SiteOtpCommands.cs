using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Domain.Entities;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Site.Public;

/// <summary>The identical answer to every send request that got past the checks, whoever the mobile belongs to.</summary>
internal static class SiteOtpMessages
{
    public const string Sent = "کد تأیید برای این شماره پیامک شد";
    public const string DemoCode = "در نسخهٔ نمایشی پیامک ارسال نمی‌شود؛ کد روی همین صفحه است.";
    public const string InvalidMobile = "لطفا شماره موبایل معتبر وارد کنید";
    public const string InvalidCaptcha = "کد امنیتی نامعتبر یا منقضی شده است. لطفاً کد امنیتی جدید دریافت کنید.";
    public const string DailyCapReached = "ارسال کد تأیید در حال حاضر ممکن نیست. لطفاً بعداً تلاش کنید.";
    public const string InvalidCode = "کد تأیید نامعتبر یا منقضی شده است. در صورت نیاز کد جدید بگیرید.";
}

/// <summary>
/// Step 1 of booking: send a code to any mobile. Unlike customer login, a code is made and sent for every mobile (customer
/// or not) and the answer is the same, so the website cannot be used to find out who is a customer. Order: captcha (one
/// attempt each), the per-mobile send limiter shared with the other code senders, the studio's daily SMS cap.
/// </summary>
public record SendSiteOtpCommand(long CaptchaId, string CaptchaCode, string Mobile, string IpAddress) : IRequest<Result<SendSiteOtpDto>>;

/// <param name="DemoCode">The code itself, on the public demo only (<see cref="DemoOptions"/>); otherwise null.</param>
public sealed record SendSiteOtpDto(string DemoCode);

public class SendSiteOtpCommandHandler(
    ICurrentTenantService tenantService,
    IStudioUnitOfWork uow,
    ICaptchaStore captchaStore,
    ISmsSender smsSender,
    ISiteSessionTokens tokens,
    IOptions<OtpDeliveryOptions> otpDelivery,
    IOptions<DemoOptions> demo,
    TimeProvider time) : IRequestHandler<SendSiteOtpCommand, Result<SendSiteOtpDto>>
{
    public async Task<Result<SendSiteOtpDto>> Handle(SendSiteOtpCommand request, CancellationToken ct)
    {
        var tenant = tenantService.CurrentTenant;
        var mobile = request.Mobile?.NormalizeMobile();
        if (mobile == null)
            return Result<SendSiteOtpDto>.Invalid(SiteOtpMessages.InvalidMobile);
        if (!await SiteGate.IsOpenAsync(uow, ct))
            return Result<SendSiteOtpDto>.NotFound(SiteGate.Closed);

        var now = DateTime.Now;
        if (!await captchaStore.TryConsumeAsync(request.CaptchaId, request.CaptchaCode, tenant.TenantId, now, ct))
            return Result<SendSiteOtpDto>.Invalid(SiteOtpMessages.InvalidCaptcha);

        var (limitSave, refusal) = await OtpSendRateLimiter.ApplyAsync(uow, tenant.TenantId, mobile, request.IpAddress, now, ct);
        if (!limitSave.Success)
            return Result<SendSiteOtpDto>.Failed(limitSave.Message);
        if (refusal != null)
            return Result<SendSiteOtpDto>.Invalid(refusal);

        var code = OtpPolicy.NewCode().ToString();
        var utcNow = time.GetUtcNow().UtcDateTime;
        var otp = new BookingOtp
        {
            TenantId = tenant.TenantId,
            Mobile = mobile,
            CodeHash = tokens.HashCode(tenant.TenantId, mobile, code),
            CreatedUtc = utcNow,
            ExpiresUtc = utcNow.AddSeconds(BookingOtp.LifetimeSeconds)
        };

        // The cap counts rows, so counting and adding happen together under one lock.
        var capped = false;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"site-otp-cap:{tenant.TenantId}", tct);
            var cap = await uow.SiteProfiles.Select(x => x.OtpDailySmsCap).FirstOrDefaultAsync(tct);
            var sentToday = await uow.BookingOtps.CountAsync(x => x.CreatedUtc > utcNow.AddHours(-24), tct);
            if (sentToday >= cap)
            {
                capped = true;
                return Result.Ok();
            }
            uow.BookingOtps.Add(otp);
            return await uow.SaveChangesAsync(tct);
        }, ct);
        if (!saved.Success)
            return Result<SendSiteOtpDto>.Failed(saved.Message);
        if (capped)
            return Result<SendSiteOtpDto>.Invalid(SiteOtpMessages.DailyCapReached);

        // The demo never texts: its visitors can type anyone's number, so the code is shown on the page instead.
        if (demo.Value.Enabled)
            return Sent(SiteOtpMessages.DemoCode, code);
        if (otpDelivery.Value.ReturnCodeInResponse) // Development only, validated at startup
            return Sent($"کد تأیید برای حالت دیباگ : {code}");

        var text = $"کد تأیید رزرو نوبت {tenant.TenantName}:{Environment.NewLine}{code}";
        var sms = await smsSender.SendSmsOTPAsync(tenant.TenantId, mobile, text, ct);
        if (!sms.Success)
        {
            otp.ConsumedUtc = utcNow; // a code nobody received must not stay valid
            await uow.SaveChangesAsync(ct);
            return Result<SendSiteOtpDto>.Failed(sms.Message);
        }
        return Sent(SiteOtpMessages.Sent);
    }

    private static Result<SendSiteOtpDto> Sent(string message, string demoCode = null)
        => new() { Message = message, Data = new SendSiteOtpDto(demoCode) };
}

public sealed record SiteSessionDto(string Token, DateTime ExpiresUtc);

/// <summary>
/// Step 2: check the code. Every failure (no code, wrong, used, expired, too many tries) answers the same. Counting a try
/// and comparing happen under one lock per mobile and the count is saved even when the code is wrong.
/// </summary>
public record VerifySiteOtpCommand(string Mobile, string Code) : IRequest<Result<SiteSessionDto>>;

public class VerifySiteOtpCommandHandler(
    ICurrentTenantService tenantService, IStudioUnitOfWork uow, ISiteSessionTokens tokens, TimeProvider time)
    : IRequestHandler<VerifySiteOtpCommand, Result<SiteSessionDto>>
{
    public async Task<Result<SiteSessionDto>> Handle(VerifySiteOtpCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var mobile = request.Mobile?.NormalizeMobile();
        var code = request.Code?.ToEnglishNumber().Trim();
        if (mobile == null || code is not { Length: 6 } || !code.All(char.IsAsciiDigit))
            return Result<SiteSessionDto>.Invalid(SiteOtpMessages.InvalidCode);
        if (!await SiteGate.IsOpenAsync(uow, ct))
            return Result<SiteSessionDto>.NotFound(SiteGate.Closed);

        var utcNow = time.GetUtcNow().UtcDateTime;
        var matched = false;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"site-otp-verify:{tenantId}:{mobile}", tct);
            var otp = await uow.BookingOtps
                .Where(x => x.Mobile == mobile && x.ConsumedUtc == null && x.ExpiresUtc > utcNow && x.Attempts < BookingOtp.MaxVerifyAttempts)
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync(tct);
            if (otp is null)
                return Result.Ok();

            otp.Attempts++;
            matched = System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                otp.CodeHash, tokens.HashCode(tenantId, mobile, code));
            if (matched)
                otp.ConsumedUtc = utcNow;
            return await uow.SaveChangesAsync(tct);
        }, ct);

        if (!saved.Success)
            return Result<SiteSessionDto>.Failed(saved.Message);
        if (!matched)
            return Result<SiteSessionDto>.Invalid(SiteOtpMessages.InvalidCode);

        var (token, expires) = tokens.Issue(tenantId, mobile);
        return Result<SiteSessionDto>.Ok(new SiteSessionDto(token, expires));
    }
}

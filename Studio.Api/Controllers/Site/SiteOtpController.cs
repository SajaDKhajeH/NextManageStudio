using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Extensions;
using Studio.Application.Common;
using Studio.Application.Features.Authentication.Commands.GenerateCaptcha;
using Studio.Application.Features.Site.Public;

namespace Studio.Api.Controllers.Site;

/// <summary>Proving a mobile on the booking website: captcha, a code by SMS, then a short-lived session token.</summary>
[EnableRateLimiting(RateLimitPolicies.SiteOtp)]
public class SiteOtpController : SiteBaseController
{
    private string ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    [HttpPost("captcha")]
    public async Task<ActionResult<Result<GenerateCaptchaDto>>> Captcha(CancellationToken ct)
        => await Mediator.Send(new GenerateCaptchaCommand(ClientIp), ct);

    public sealed record SendOtpBody(long CaptchaId, string CaptchaCode, string Mobile);

    [HttpPost("otp/send")]
    public async Task<ActionResult<Result<SendSiteOtpDto>>> Send([FromBody] SendOtpBody body, CancellationToken ct)
        // The address recorded for throttling is the connection's, never a value from the body.
        => await Mediator.Send(new SendSiteOtpCommand(body.CaptchaId, body.CaptchaCode, body.Mobile, ClientIp), ct);

    public sealed record VerifyOtpBody(string Mobile, string Code);

    [HttpPost("otp/verify")]
    public async Task<ActionResult<Result<SiteSessionDto>>> Verify([FromBody] VerifyOtpBody body, CancellationToken ct)
        => await Mediator.Send(new VerifySiteOtpCommand(body.Mobile, body.Code), ct);
}

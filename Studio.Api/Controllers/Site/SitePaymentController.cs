using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Extensions;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.ShortUrl.Commands;
using Studio.Application.Features.Site.Public;
using Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult;

namespace Studio.Api.Controllers.Site;

/// <summary>Paying the deposit of a booking at the studio's gateway, from the website.</summary>
[EnableRateLimiting(RateLimitPolicies.SiteSubmit)]
public class SitePaymentController : SiteBaseController
{
    public sealed record StartBody(string TrackingCode);

    /// <summary>Starts or restarts the payment of a request waiting for it; answers with the gateway address to go to.</summary>
    [HttpPost("payments")]
    [SiteSession]
    public async Task<ActionResult<Result<SitePaymentStartDto>>> Start([FromBody] StartBody body, CancellationToken ct)
        => await Mediator.Send(new StartSitePaymentCommand(body.TrackingCode, new ClickInfoDto
        {
            UserAgent = HttpContext.Request.Headers.UserAgent.ToString(),
            Referrer = HttpContext.Request.Headers.Referer.ToString(),
            IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        }), ct);

    public sealed record ResultBody(string Transaction, string Authority, string Status);

    /// <summary>
    /// The return from the gateway. No session: the customer's browser may have lost it, and the unguessable transaction id is the
    /// credential. Safe to repeat: a payment is credited once.
    /// </summary>
    [HttpPost("payments/result")]
    public async Task<ActionResult<Result<OnlinePaymentSetResultDto>>> PaymentResult([FromBody] ResultBody body, CancellationToken ct)
        => await Mediator.Send(new CompleteSitePaymentCommand(body.Transaction, body.Authority, body.Status), ct);
}

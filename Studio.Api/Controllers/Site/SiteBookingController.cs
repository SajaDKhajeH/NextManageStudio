using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Extensions;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.Site.Public;

namespace Studio.Api.Controllers.Site;

/// <summary>Booking with a proven mobile (header <c>X-Site-Session</c>): keeping a time, then submitting.</summary>
[SiteSession]
[EnableRateLimiting(RateLimitPolicies.SiteSubmit)]
public class SiteBookingController : SiteBaseController
{
    public sealed record HoldBody(long TopicId, long HallId, string Date, string Start);

    /// <summary>Keeps the chosen time for the mobile of the session; answers with the payment options for the next step.</summary>
    [HttpPost("holds")]
    public async Task<ActionResult<Result<SiteHoldDto>>> Hold([FromBody] HoldBody body, CancellationToken ct)
        => await Mediator.Send(new CreateSiteHoldCommand(body.TopicId, body.HallId, body.Date, body.Start), ct);

    [HttpDelete("holds/{code}")]
    public async Task<ActionResult<Result>> ReleaseHold(string code, CancellationToken ct)
        => await Mediator.Send(new ReleaseSiteHoldCommand(code), ct);
}

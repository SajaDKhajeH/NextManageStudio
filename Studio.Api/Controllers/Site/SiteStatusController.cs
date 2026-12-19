using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Site.Public;

namespace Studio.Api.Controllers.Site;

/// <summary>Where a request stands, by its tracking code (the customer may come back later, without confirming the mobile again).</summary>
public class SiteStatusController : SiteBaseController
{
    [HttpGet("requests/{code}")]
    public async Task<ActionResult<Result<SiteRequestStatusDto>>> Get(string code, CancellationToken ct)
        => await Mediator.Send(new GetSiteRequestStatusQuery(code), ct);
}

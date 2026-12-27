using Microsoft.AspNetCore.Mvc;
using Studio.Api.Extentions;
using Studio.Api.Filter;
using Studio.Application.Features.Site.Leads;

namespace Studio.Api.Controllers.Public;

/// <summary>
/// Requests from the studio's own website, sent by its server with the studio's API key. Not one of the booking website's
/// endpoints next to it under <c>api/site</c>, which customers' browsers call.
/// </summary>
[Route("api/site/leads")]
[RequireApiKey]
public class SiteLeadsController : PublicBaseController
{
    /// <remarks>
    /// The sender keeps a request until it reads a 2xx, so a failure must never answer 200, whatever
    /// <c>ApiResponses:MapFailuresToHttpStatusCodes</c> says.
    /// </remarks>
    [HttpPost]
    [RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> Receive([FromBody] ReceiveSiteLeadCommand command, CancellationToken ct)
        => (await Mediator.Send(command, ct)).ToActionResult();
}

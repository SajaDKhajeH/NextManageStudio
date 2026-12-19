using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Site.Public;
using Studio.Shared.Attributes;

namespace Studio.Api.Controllers.Site;

/// <summary>What the booking website shows before the customer picks a time: brand, types, branches and halls, images.</summary>
public class SiteCatalogController : SiteBaseController
{
    [HttpGet("bootstrap")]
    public async Task<ActionResult<Result<SiteBootstrapDto>>> Bootstrap(CancellationToken ct)
        => await Mediator.Send(new GetSiteBootstrapQuery(), ct);

    [HttpGet("halls")]
    public async Task<ActionResult<Result<List<SiteLocationDto>>>> Halls([FromQuery] long topicId, CancellationToken ct)
        => await Mediator.Send(new GetSiteHallsQuery(topicId), ct);

    /// <summary>
    /// Logo and samples. An image tag sends no <c>Origin</c>, so the studio is the one that owns the image (found by its
    /// unguessable id) instead of the one named by the origin; the feature and site switches are still checked there.
    /// </summary>
    [HttpGet("media/{id:guid}")]
    [AllowAnonymousTenant]
    public async Task<IActionResult> Media(Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetSiteMediaQuery(id), ct);
        if (!result.Success)
            return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "public, max-age=86400";
        return File(result.Data.Content, result.Data.ContentType);
    }
}

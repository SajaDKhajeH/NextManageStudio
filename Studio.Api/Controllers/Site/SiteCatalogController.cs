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

    /// <summary>Name and logo, answered even while the studio has switched its website off (bootstrap then answers 404).</summary>
    [HttpGet("brand")]
    public async Task<ActionResult<Result<SiteBrandDto>>> Brand(CancellationToken ct)
        => await Mediator.Send(new GetSiteBrandQuery(), ct);

    [HttpGet("halls")]
    public async Task<ActionResult<Result<List<SiteLocationDto>>>> Halls([FromQuery] long topicId, CancellationToken ct)
        => await Mediator.Send(new GetSiteHallsQuery(topicId), ct);

    /// <summary>Capacity of each day of a Persian month for a hall and type.</summary>
    [HttpGet("calendar")]
    public async Task<ActionResult<Result<List<SiteCalendarDayDto>>>> Calendar(
        [FromQuery] long topicId, [FromQuery] long hallId, [FromQuery] int year, [FromQuery] int month, CancellationToken ct)
        => await Mediator.Send(new GetSiteCalendarQuery(topicId, hallId, year, month), ct);

    /// <summary>The times of one day (<c>date</c> as <c>1405/09/30</c>), free or taken.</summary>
    [HttpGet("slots")]
    public async Task<ActionResult<Result<SiteSlotsDto>>> Slots(
        [FromQuery] long topicId, [FromQuery] long hallId, [FromQuery] string date, CancellationToken ct)
        => await Mediator.Send(new GetSiteSlotsQuery(topicId, hallId, date), ct);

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

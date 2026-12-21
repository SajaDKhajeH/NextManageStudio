using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.Site.Admin;
using Studio.Shared.Constants;

namespace Studio.Api.Controllers;

/// <summary>
/// The inbox of booking-website requests for the secretary (<c>SiteRequests.aspx</c>): look at the receipt, approve, refuse.
/// Admin, or a Secretary with the «درخواست‌های وب‌سایت» page; the handlers check that again.
/// </summary>
[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
[RequireTenantFeature(TenantFeatureKeys.BookingWebsite)]
public class SiteRequestsController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<SiteRequestListDto>>> List([FromQuery] string view, [FromQuery] int pageIndex, [FromQuery] int pageSize, CancellationToken ct)
        => await Mediator.Send(new GetSiteRequestsQuery(view, pageIndex, pageSize == 0 ? 30 : pageSize), ct);

    [HttpGet]
    public async Task<ActionResult<Result<int>>> Count(CancellationToken ct) => await Mediator.Send(new GetSiteRequestCountQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<SiteRequestDetailDto>>> Get([FromQuery] long id, CancellationToken ct) => await Mediator.Send(new GetSiteRequestQuery(id), ct);

    /// <summary>The receipt picture/PDF. Private, never sniffed, and sandboxed so a hostile PDF or SVG-looking file cannot run in the panel's origin.</summary>
    [HttpGet]
    public async Task<IActionResult> Receipt([FromQuery] long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetSiteRequestReceiptQuery(id), ct);
        if (!result.Success)
            return result.ErrorType == ErrorType.Forbidden ? Forbid() : NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'; img-src 'self' data:; style-src 'unsafe-inline'";
        return File(result.Data.Content, result.Data.ContentType);
    }

    /// <summary>The sample photo the customer chose with the request (a JPG/PNG/WEBP checked at upload). Private, never sniffed.</summary>
    [HttpGet]
    public async Task<IActionResult> Sample([FromQuery] long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetSiteRequestSampleQuery(id), ct);
        if (!result.Success)
            return result.ErrorType == ErrorType.Forbidden ? Forbid() : NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, max-age=3600";
        return File(result.Data.Content, result.Data.ContentType);
    }

    [HttpPost]
    public async Task<ActionResult<Result>> Approve(ApproveSiteRequestCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> Reject(RejectSiteRequestCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> Resolve(ResolveSiteRequestCommand command, CancellationToken ct) => await Mediator.Send(command, ct);
}

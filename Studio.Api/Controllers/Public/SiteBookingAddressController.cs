using Microsoft.AspNetCore.Mvc;
using Studio.Api.Extentions;
using Studio.Api.Filter;
using Studio.Application.Features.Site.Public;

namespace Studio.Api.Controllers.Public;

/// <summary>
/// Read by the server of the studio's own website with the studio's API key, like <see cref="SiteLeadsController"/>: where its
/// «ثبت نوبت» button leads. Not one of the booking website's endpoints.
/// </summary>
[Route("api/site/booking-address")]
[RequireApiKey]
public class SiteBookingAddressController : PublicBaseController
{
    /// <remarks>200 with <c>url: null</c> means "no button"; any failure means "keep what you know".</remarks>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
        => (await Mediator.Send(new GetBookingAddressQuery(), ct)).ToActionResult();
}

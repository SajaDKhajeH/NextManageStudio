using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Extensions;
using Studio.Api.Filter;
using Studio.Shared.Attributes;
using Studio.Shared.Constants;

namespace Studio.Api.Controllers.Site;

/// <summary>
/// Base of the online booking website API (<c>api/site/*</c>), called anonymously from customers' browsers. Only studios
/// the platform gave the website to are served. Actions read by default; one that sends or checks a code must use
/// <see cref="RateLimitPolicies.SiteOtp"/> and one that books or pays <see cref="RateLimitPolicies.SiteSubmit"/>.
/// </summary>
[AllowAnonymous]
[SiteTenantResolution]
[Route("api/site"), ApiController]
[EnableRateLimiting(RateLimitPolicies.SiteRead)]
[RequireTenantFeature(TenantFeatureKeys.BookingWebsite)]
public abstract class SiteBaseController : ControllerBase
{
    private ISender? _mediator;

    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();
}

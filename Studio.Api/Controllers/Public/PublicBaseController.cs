using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Extensions;
using Studio.Api.Filter;
namespace Studio.Api.Controllers.Public;

[AllowAnonymous]
[Route("api/public/[controller]"), ApiController]
[Consumes("application/json")]
[ApiExplorerSettings(GroupName = "public")]
[EnableRateLimiting(RateLimitPolicies.PublicApi)]
[PublicTenantRateLimit]
public abstract class PublicBaseController : ControllerBase
{
    private ISender? _mediator;

    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();
}



using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Filter;

namespace Studio.Api.Controllers.Public;

[AllowAnonymous]
[Route("api/public/[controller]"), CatchExceptionFilter, ApiController]
[Consumes("application/json")]
[ApiExplorerSettings(GroupName = "public")]
[EnableRateLimiting("PublicApiKeyPolicy")]
public abstract class PublicBaseController : ControllerBase
{
    private ISender? _mediator;

    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();
}



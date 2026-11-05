using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace Studio.Api.Controllers.Public;

[AllowAnonymous]
[Route("api/public/[controller]"), ApiController]
[Consumes("application/json")]
[ApiExplorerSettings(GroupName = "public")]
[EnableRateLimiting("PublicApiKeyPolicy")]
public abstract class PublicBaseController : ControllerBase
{
    private ISender? _mediator;

    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();
}



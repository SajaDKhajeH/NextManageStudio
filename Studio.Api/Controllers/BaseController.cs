using MediatR;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Filter;

namespace Studio.Api.Controllers;

[Route("[controller]/[action]"), CatchExceptionFilter, ApiController]
[Consumes("application/json")]
public abstract class BaseController : ControllerBase
{
    private ISender? _mediator;

    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();
}

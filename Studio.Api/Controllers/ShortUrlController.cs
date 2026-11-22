using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.ShortUrl.Commands;

namespace Studio.Api.Controllers;

public class ShortUrlController : BaseController
{
    [HttpPost]
    [AllowAnonymous] // public short link (r.aspx, ProjectRules.aspx)
    public async Task<ActionResult<Result<UrlClickDto>>> Click([FromBody] UrlClickCommand command)
    {
        var httpContext = HttpContext;

        command.ClickInfo = new ClickInfoDto
        {
            UserAgent = httpContext.Request.Headers["User-Agent"].ToString(),
            Referrer = httpContext.Request.Headers["Referer"].ToString(),
            IPAddress = httpContext.Connection.RemoteIpAddress?.ToString()
        };

        return await Mediator.Send(command);
    }
}
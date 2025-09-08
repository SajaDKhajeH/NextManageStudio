using Microsoft.AspNetCore.Mvc;
using Studio.Api.Extentions;
using Studio.Application.Features.ShortUrl.Commands;

namespace Studio.Api.Controllers
{
    public class ShortUrlController : BaseController
    {
        [HttpPost("short-url/click")]
        public async Task<IActionResult> ClickShortUrl([FromBody] UrlClickCommand command)
        {
            var httpContext = HttpContext;

            command.ClickInfo = new ClickInfoDto
            {
                UserAgent = httpContext.Request.Headers["User-Agent"].ToString(),
                Referrer = httpContext.Request.Headers["Referer"].ToString(),
                IPAddress = httpContext.Connection.RemoteIpAddress?.ToString()
            };

            var result = await Mediator.Send(command);
            return result.ToActionResult();
        }

    }
}

using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.ShortUrl.Commands;
using Studio.Application.Features.Transactions.Commands.CreateOnlinePayment;

namespace Studio.Api.Controllers;

public class PaymentGatewayController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<string>>> Create(CreateOnlinePaymentCommand command, CancellationToken ct)
    {
        var httpContext = HttpContext;

        command.ClickInfo = new ClickInfoDto
        {
            UserAgent = httpContext.Request.Headers["User-Agent"].ToString(),
            Referrer = httpContext.Request.Headers["Referer"].ToString(),
            IPAddress = httpContext.Connection.RemoteIpAddress?.ToString()
        };

        return await Mediator.Send(command, ct);
    }
    [HttpPost]
    public async Task<ActionResult<Result<string>>> Result(CreateOnlinePaymentCommand command, CancellationToken ct)
    {
        var httpContext = HttpContext;

        command.ClickInfo = new ClickInfoDto
        {
            UserAgent = httpContext.Request.Headers["User-Agent"].ToString(),
            Referrer = httpContext.Request.Headers["Referer"].ToString(),
            IPAddress = httpContext.Connection.RemoteIpAddress?.ToString()
        };

        return await Mediator.Send(command, ct);
    }
}
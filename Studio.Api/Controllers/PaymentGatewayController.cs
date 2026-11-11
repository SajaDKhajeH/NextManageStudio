using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.ShortUrl.Commands;
using Studio.Application.Features.Transactions.Commands.CreateOnlinePayment;
using Studio.Application.Features.Transactions.Commands.CustomerCreateOnlinePayment;
using Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult;

namespace Studio.Api.Controllers;

public class PaymentGatewayController : BaseController
{
    [HttpPost]
    [AllowAnonymous] // paid from the public short link (r.aspx)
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
    [Authorize(Policy = StudioPolicies.Customer)]
    public async Task<ActionResult<Result<string>>> CreateCustomerPayment(CancellationToken ct)
    {
        var httpContext = HttpContext;
        var command = new CustomerCreateOnlinePaymentCommand();
        command.ClickInfo = new ClickInfoDto
        {
            UserAgent = httpContext.Request.Headers["User-Agent"].ToString(),
            Referrer = httpContext.Request.Headers["Referer"].ToString(),
            IPAddress = httpContext.Connection.RemoteIpAddress?.ToString()
        };

        return await Mediator.Send(command, ct);
    }
    [HttpPost]
    [AllowAnonymous] // gateway return page (PayResult.aspx)
    public async Task<ActionResult<Result<OnlinePaymentSetResultDto>>> Result(OnlinePaymentSetResultCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
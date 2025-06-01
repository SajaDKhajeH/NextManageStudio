using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Payments.Commands.CreatePayment;
using Studio.Application.Features.Payments.Commands.DeletePayment;
using Studio.Application.Features.Payments.Queries.GetPayments;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = "Admin,Secretary")]
public class PayController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create([FromBody] CreatePaymentCommand command)
    => await Mediator.Send(command);
    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeletePaymentCommand command)
    => await Mediator.Send(command);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<PayDto>>> GetPayments([FromQuery] GetPaymentsQuery query)
        => await Mediator.Send(query);
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Features.Payments.Queries.GetPayments;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = "Admin,Secretary")]
public class PayController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<PayDto>>> GetPayments([FromQuery] GetPaymentsQuery query)
        => await Mediator.Send(query);
}

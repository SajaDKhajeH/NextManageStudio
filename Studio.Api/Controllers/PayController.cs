using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Payments.Commands.CreatePayment;
using Studio.Application.Features.Payments.Commands.DeletePayment;
using Studio.Application.Features.Payments.Queries.GetPayments;
using Studio.Application.Features.Payments.Queries.GetPaymentsOfProject;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class PayController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<long>>> Create([FromBody] CreatePaymentCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeletePaymentCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<PayDto>>> GetPayments([FromQuery] GetPaymentsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<List<PaymentsOfProjectDto>>> PaymentsOfProject([FromQuery] GetAllPaymentsOfProjectQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}

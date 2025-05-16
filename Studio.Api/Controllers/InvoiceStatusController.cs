using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.InvoiceStatuses.Commands.CreateInvoiceStatus;
using Studio.Application.Features.InvoiceStatuses.Commands.DeleteInvoiceStatus;
using Studio.Application.Features.InvoiceStatuses.Queries.GetAllStatuses;
using Studio.Application.Features.InvoiceStatuses.Queries.GetStatuses;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class InvoiceStatusController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<List<InvoiceStatusDto>>> GetAll([FromQuery] GetAllStatusesQuery query)
        => await Mediator.Send(query);
    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] int id)
    => await Mediator.Send(new DeleteInvoiceStatusCommand(id));
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetStatusesDto>>> GetStatuses([FromQuery] GetStatusesQuery query)
    => await Mediator.Send(query);
    [HttpPost]
    public async Task<ActionResult<Result<int>>> Create(CreateInvoiceStatusCommand command)
        => await Mediator.Send(command);
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Invoices.Commands.CreateInvoice;
using Studio.Application.Features.Invoices.Commands.DeleteInvoice;
using Studio.Application.Features.Invoices.Commands.UpdateDeliveredStatus;
using Studio.Application.Features.Invoices.Commands.UpdateInvoice;
using Studio.Application.Features.Invoices.Queries;
using Studio.Application.Features.Invoices.Queries.GetInvoice;
using Studio.Application.Features.Invoices.Queries.GetInvoices;
using Studio.Application.Features.Invoices.Queries.GetInvoicesOfProject;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class InvoiceController : BaseController
{
    [HttpPost]
    [Authorize(Roles = "Admin,Secretary")]
    public async Task<ActionResult<Result<Guid>>> Create(CreateInvoiceCommand command)
        => await Mediator.Send(command);
    [HttpPut]
    [Authorize(Roles = "Admin,Secretary")]
    public async Task<ActionResult<Result<Guid>>> Update(UpdateInvoiceCommand command)
        => await Mediator.Send(command);
    [HttpDelete]
    [Authorize("Admin")]
    public async Task<ActionResult<Result>> Delete([FromQuery] Guid id)
    {
        var command = new DeleteInvoiceCommand(id);
        return await Mediator.Send(command);
    }
    [HttpPut("UpdateDeliveredStatus")]
    public async Task<ActionResult<Result>> UpdateDeliveredStatus(UpdateInvoiceDeliveredStatusCommand command)
        => await Mediator.Send(command);
    [HttpGet]
    public async Task<ActionResult<Result<GetInvoiceDto>>> Get([FromQuery] GetInvoiceQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<InvoiceDto>>> GetInvoices([FromQuery] GetInvoicesQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<Result<GetInvoiceDto>>> GetForPrint([FromQuery] GetInvoiceQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<List<InvoicesOfProjectDto>>> InvoicesOfProject([FromQuery] GetAllInvoicesOfProjectQuery query)
        => await Mediator.Send(query);
    
}

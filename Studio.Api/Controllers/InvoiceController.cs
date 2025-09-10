using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Invoices.Commands.CreateInvoice;
using Studio.Application.Features.Invoices.Commands.DeleteInvoice;
using Studio.Application.Features.Invoices.Commands.UpdateInvoice;
using Studio.Application.Features.Invoices.Queries;
using Studio.Application.Features.Invoices.Queries.GetForPrint;
using Studio.Application.Features.Invoices.Queries.GetInvoice;
using Studio.Application.Features.Invoices.Queries.GetInvoices;
using Studio.Application.Features.Invoices.Queries.GetInvoicesOfProject;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class InvoiceController : BaseController
{
    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<long>>> Create(CreateInvoiceCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPut]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<long>>> Update(UpdateInvoiceCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpDelete]
    [Authorize(AuthRolesConstants.Admin)]
    public async Task<ActionResult<Result>> Delete([FromQuery] long id, CancellationToken ct)
    {
        var command = new DeleteInvoiceCommand(id);
        return await Mediator.Send(command, ct);
    }
    [HttpGet]
    public async Task<ActionResult<Result<GetInvoiceDto>>> Get([FromQuery] GetInvoiceQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<InvoiceDto>>> GetInvoices([FromQuery] GetInvoicesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<Result<GetInvoiceForPrintDto>>> GetForPrint([FromQuery] GetInvoiceForPrintQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<List<InvoicesOfProjectDto>>> InvoicesOfProject([FromQuery] GetAllInvoicesOfProjectQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

}

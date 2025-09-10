using Microsoft.AspNetCore.Mvc;
using Studio.Application.Dtos;
using Studio.Application.Features.InvoiceChanges.Queries.GetAllInvoiceChanges;

namespace Studio.Api.Controllers;

public class InvoiceChangeController: BaseController
{
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAll([FromQuery] GetAllInvoiceChangesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}

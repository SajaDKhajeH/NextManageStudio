using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Dtos;
using Studio.Application.Features.InvoiceChanges.Queries.GetAllInvoiceChanges;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class InvoiceChangeController: BaseController
{
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAll([FromQuery] GetAllInvoiceChangesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}

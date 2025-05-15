using Microsoft.AspNetCore.Mvc;
using Studio.Application.Dtos;
using Studio.Application.Features.InvoiceStatuses.Queries.GetAllStatuses;

namespace Studio.Api.Controllers;

public class InvoiceStatusController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto<int>>>> GetAll([FromQuery] GetAllStatusesQuery query)
        => await Mediator.Send(query);
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Costs.Commands.CreateCost;
using Studio.Application.Features.Costs.Commands.DeleteCost;
using Studio.Application.Features.Costs.Commands.UpdateCost;
using Studio.Application.Features.Costs.Queries.GetCost;
using Studio.Application.Features.Costs.Queries.GetCosts;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class CostController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create([FromBody] CreateCostCommand command, CancellationToken ct)
     => await Mediator.Send(command, ct);
    [HttpPut]
    public async Task<ActionResult<Result<Guid>>> Update(UpdateCostCommand command, CancellationToken ct)
    => await Mediator.Send(command, ct);
    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] Guid id, CancellationToken ct)
    {
        var command = new DeleteCostCommand(id);
        return await Mediator.Send(command, ct);
    }
    [HttpGet]
    public async Task<ActionResult<Result<GetCostDto>>> GetCost([FromQuery] Guid id, CancellationToken ct)
    {
        var query = new GetCostQuery(id);
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<CostDto>>> GetCosts([FromQuery] GetCostsQuery query, CancellationToken ct)
    => await Mediator.Send(query, ct);
}

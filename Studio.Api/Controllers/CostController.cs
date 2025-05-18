using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Costs.Commands.CreateCost;
using Studio.Application.Features.Costs.Commands.DeleteCost;
using Studio.Application.Features.Costs.Commands.UpdateCost;
using Studio.Application.Features.Costs.Queries.GetCost;
using Studio.Application.Features.Costs.Queries.GetCosts;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = "Admin,Secretary")]
public class CostController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create([FromBody] CreateCostCommand command)
     => await Mediator.Send(command);
    [HttpPut]
    public async Task<ActionResult<Result<Guid>>> Update(UpdateCostCommand command)
    => await Mediator.Send(command);
    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] Guid id)
    {
        var command = new DeleteCostCommand(id);
        return await Mediator.Send(command);
    }
    [HttpGet]
    public async Task<ActionResult<Result<GetCostDto>>> GetCost([FromQuery] Guid id)
    {
        var query = new GetCostQuery(id);
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<CostDto>>> GetCosts([FromQuery] GetCostsQuery query)
    => await Mediator.Send(query);
}

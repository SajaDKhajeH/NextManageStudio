using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Costs;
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
    public async Task<ActionResult<Result<long>>> Create([FromBody] CreateCostCommand command, CancellationToken ct)
     => await Mediator.Send(command, ct);
    [HttpPut]
    public async Task<ActionResult<Result<long>>> Update(UpdateCostCommand command, CancellationToken ct)
    => await Mediator.Send(command, ct);
    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] long id, CancellationToken ct)
    {
        var command = new DeleteCostCommand(id);
        return await Mediator.Send(command, ct);
    }
    [HttpGet]
    public async Task<ActionResult<Result<GetCostDto>>> GetCost([FromQuery] long id, CancellationToken ct)
    {
        var query = new GetCostQuery(id);
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<CostDto>>> GetCosts([FromQuery] GetCostsQuery query, CancellationToken ct)
    => await Mediator.Send(query, ct);

    /// <summary>Projects to choose from in the expense form, found by the customer's name or the project code.</summary>
    [HttpGet]
    public async Task<ActionResult<Result<List<CostProjectDto>>>> Projects([FromQuery] string? search, CancellationToken ct)
        => await Mediator.Send(new FindCostProjectsQuery(search), ct);
}

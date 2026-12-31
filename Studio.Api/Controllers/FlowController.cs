using Microsoft.AspNetCore.Mvc;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.Flows;
using Studio.Domain.Enums;

namespace Studio.Api.Controllers;

/// <summary>The studio's flows (Flows.aspx): what happens by itself after a step, a status, a deposit or a cancelled appointment.</summary>
[Authorize(Policy = StudioPolicies.Staff)]
[RequirePage(Pages.Flows)]
public class FlowController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<FlowWorkspaceDto>>> Workspace(CancellationToken ct) => await Mediator.Send(new GetFlowWorkspaceQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<FlowHistoryDto>>> History([FromQuery] FlowHistoryQuery query, CancellationToken ct) => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<ActionResult<Result<long>>> Save(SaveFlowCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPut]
    public async Task<ActionResult<Result>> SetEnabled(SetFlowEnabledCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete(long id, CancellationToken ct) => await Mediator.Send(new DeleteFlowCommand(id), ct);
}

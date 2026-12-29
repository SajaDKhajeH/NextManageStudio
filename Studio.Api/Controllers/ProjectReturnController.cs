using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.ProjectReturns;
using Studio.Domain.Enums;

namespace Studio.Api.Controllers;

/// <summary>Projects that went back to an earlier stage, and the corrections still waiting. Recorded by the stage changes themselves.</summary>
[Authorize(Roles = AuthRolesConstants.AllStaffs)]
public class ProjectReturnController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<List<ProjectCorrectionDto>>>> OpenCorrections(CancellationToken ct)
        => await Mediator.Send(new GetOpenCorrectionsQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<ProjectReturnDto>>>> History([FromQuery] long projectId, CancellationToken ct)
        => await Mediator.Send(new GetProjectReturnsQuery(projectId), ct);

    [HttpGet]
    public async Task<ActionResult<Result<ProjectReturnMarkDto>>> Mark([FromQuery] long projectId, [FromQuery] ProjectWorkKind? work, CancellationToken ct)
        => await Mediator.Send(new GetProjectReturnMarkQuery(projectId, work), ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<ProjectWorkPeopleDto>>>> Works([FromQuery] long projectId, CancellationToken ct)
        => await Mediator.Send(new GetReturnWorksQuery(projectId), ct);

    [HttpPatch]
    public async Task<ActionResult<Result>> Corrected(MarkCorrectedCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}

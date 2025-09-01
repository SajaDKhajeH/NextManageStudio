using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.ProjectStatuses.Commands.CreateProjectStatus;
using Studio.Application.Features.ProjectStatuses.Commands.DeleteProjectStatus;
using Studio.Application.Features.ProjectStatuses.Commands.UpdateProjectStatus;
using Studio.Application.Features.ProjectStatuses.Queries.GetAllProjectStatuses;
using Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatus;
using Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatuses;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class ProjectStatusController : BaseController
{
    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<Guid>>> Create(CreateProjectStatusCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPut]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<Guid>>> Update(UpdateProjectStatusCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetProjectStatusesDto>>> GetProjectStatuses([FromQuery] GetProjectStatusesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<Result<GetProjectStatusDto>>> Get([FromQuery] GetProjectStatusQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<List<GetProjectStatusesDto>>> GetAllProjectStatuses([FromQuery] GetAllProjectStatusesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeleteProjectStatusCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}

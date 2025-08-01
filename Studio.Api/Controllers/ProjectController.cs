using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.Projects.Commands.ChangeProjectStatus;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.DeleteProject;
using Studio.Application.Features.Projects.Commands.FailedProject;
using Studio.Application.Features.Projects.Queries.GetAllProjects;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;
using Studio.Application.Features.Projects.Queries.GetCheckList;
using Studio.Application.Features.Projects.Queries.GetProject;
using Studio.Application.Features.Schedules.Commands.CancelSchedule;

namespace Studio.Api.Controllers;

public class ProjectController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateProjectCommand command)
        => await Mediator.Send(command);
    [HttpPatch]
    public async Task<ActionResult<Result>> ChangeStatus(ChangeProjectStatusCommand command)
        => await Mediator.Send(command);
    [HttpPatch]
    public async Task<ActionResult<Result>> Failed(FailedProjectCommand command)
        => await Mediator.Send(command);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeleteProjectCommand command)
    {
        return await Mediator.Send(command);
    }

    [HttpGet]
    public async Task<ActionResult<List<ProjectCheckListDto>>> GetCheckList([FromQuery] GetCheckListQuery query)
    => await Mediator.Send(query);

    [HttpGet]
    public async Task<ActionResult<Result<List<GetAllProjectsWithDetailViewModel>>>> GetAllProjectsWithDetail([FromQuery] GetAllProjectsWithDetailQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllProjects([FromQuery] GetAllProjectsQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<Result<CreateProjectCommand>>> Get([FromQuery] GetProjectQuery query)
        => await Mediator.Send(query);
}

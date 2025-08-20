using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.Projects.Commands.ChangeProjectStatus;
using Studio.Application.Features.Projects.Commands.CheckListDone;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.DeleteProject;
using Studio.Application.Features.Projects.Commands.FailedProject;
using Studio.Application.Features.Projects.Commands.SendMessage;
using Studio.Application.Features.Projects.Commands.UpdateProject;
using Studio.Application.Features.Projects.Dtos;
using Studio.Application.Features.Projects.Queries.GetAllProjects;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;
using Studio.Application.Features.Projects.Queries.GetCheckList;
using Studio.Application.Features.Projects.Queries.GetProject;
using Studio.Application.Features.Projects.Queries.GetProjectLogs;
using Studio.Shared.Dtos;
using System.Threading;

namespace Studio.Api.Controllers;

public class ProjectController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateProjectCommand command, CancellationToken cancellationToken)
        => await Mediator.Send(command, cancellationToken);
    [HttpPut]
    public async Task<ActionResult<Result>> Update(UpdateProjectCommand command, CancellationToken cancellationToken)
        => await Mediator.Send(command, cancellationToken);
    [HttpPatch]
    public async Task<ActionResult<Result>> ChangeStatus(ChangeProjectStatusCommand command, CancellationToken cancellationToken)
        => await Mediator.Send(command, cancellationToken);
    [HttpPatch]
    public async Task<ActionResult<Result>> Failed(FailedProjectCommand command, CancellationToken cancellationToken)
        => await Mediator.Send(command, cancellationToken);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeleteProjectCommand command, CancellationToken cancellationToken)
        => await Mediator.Send(command, cancellationToken);

    [HttpGet]
    public async Task<ActionResult<List<ProjectCheckListDto>>> GetCheckList([FromQuery] GetCheckListQuery query, CancellationToken cancellationToken)
        => await Mediator.Send(query, cancellationToken);

    [HttpGet]
    public async Task<ActionResult<Result<List<GetAllProjectsWithDetailViewModel>>>> GetAllProjectsWithDetail([FromQuery] GetAllProjectsWithDetailQuery query, CancellationToken cancellationToken)
        => await Mediator.Send(query, cancellationToken);

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllProjects([FromQuery] GetAllProjectsQuery query, CancellationToken cancellationToken)
        => await Mediator.Send(query, cancellationToken);
    [HttpGet]
    public async Task<ActionResult<Result<CreateProjectCommand>>> Get([FromQuery] GetProjectQuery query, CancellationToken cancellationToken)
        => await Mediator.Send(query, cancellationToken);
    [HttpPut]
    public async Task<ActionResult<Result>> SetCheckListDone(CheckListDoneCommand query, CancellationToken cancellationToken)
        => await Mediator.Send(query, cancellationToken);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetProjectLogsDto>>> GetLogs([FromQuery] GetProjectLogsQuery query, CancellationToken cancellationToken)
        => await Mediator.Send(query, cancellationToken);
    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Result<List<Result>>>> SendSms(ProjectSendMessageCommand command, CancellationToken cancellationToken)
        => await Mediator.Send(command, cancellationToken);
}

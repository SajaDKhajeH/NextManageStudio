using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.Products.Queries.GetProducts;
using Studio.Application.Features.Projects.Commands.ChangeProjectStatus;
using Studio.Application.Features.Projects.Commands.CheckListDone;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.DeleteProject;
using Studio.Application.Features.Projects.Commands.FailedProject;
using Studio.Application.Features.Projects.Commands.UpdateProject;
using Studio.Application.Features.Projects.Dtos;
using Studio.Application.Features.Projects.Queries.GetAllProjects;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForDesigner;
using Studio.Application.Features.Projects.Queries.GetCheckList;
using Studio.Application.Features.Projects.Queries.GetProject;
using Studio.Application.Features.Projects.Queries.GetProjectLogs;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class ProjectController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateProjectCommand command)
        => await Mediator.Send(command);
    [HttpPut]
    public async Task<ActionResult<Result>> Update(UpdateProjectCommand command)
        => await Mediator.Send(command);
    [HttpPatch]
    public async Task<ActionResult<Result>> ChangeStatus(ChangeProjectStatusCommand command)
        => await Mediator.Send(command);
    [HttpPatch]
    public async Task<ActionResult<Result>> Failed(FailedProjectCommand command)
        => await Mediator.Send(command);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeleteProjectCommand command)
        => await Mediator.Send(command);

    [HttpGet]
    public async Task<ActionResult<List<ProjectCheckListDto>>> GetCheckList([FromQuery] GetCheckListQuery query)
        => await Mediator.Send(query);

    [HttpGet]
    public async Task<ActionResult<Result<List<GetAllProjectsWithDetailViewModel>>>> GetAllProjectsWithDetail([FromQuery] GetAllProjectsWithDetailQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<Result<List<GetAllProjectsWithDetailForDesignerViewModel>>>> GetAllProjectsWithDetailForDesigner([FromQuery] GetAllProjectsWithDetailForDesignerQuery query)
        => await Mediator.Send(query);
    
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllProjects([FromQuery] GetAllProjectsQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<Result<CreateProjectCommand>>> Get([FromQuery] GetProjectQuery query)
        => await Mediator.Send(query);
    [HttpPut]
    public async Task<ActionResult<Result>> SetCheckListDone(CheckListDoneCommand query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetProjectLogsDto>>> GetLogs([FromQuery] GetProjectLogsQuery query)
        => await Mediator.Send(query);
}

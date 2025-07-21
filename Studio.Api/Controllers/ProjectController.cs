using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Queries.GetCheckList;

namespace Studio.Api.Controllers;

public class ProjectController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateProjectCommand command)
        => await Mediator.Send(command);

    [HttpGet]
    public async Task<ActionResult<List<ProjectCheckListDto>>> GetCheckList([FromQuery] GetCheckListQuery query)
    => await Mediator.Send(query);
}

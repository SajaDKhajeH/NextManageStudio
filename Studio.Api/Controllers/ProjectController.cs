using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Projects.Commands.CreateProject;

namespace Studio.Api.Controllers;

public class ProjectController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateProjectCommand command)
        => await Mediator.Send(command);
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.ProjectStatuses.Commands.CreateProjectStatus;

namespace Studio.Api.Controllers;

public class ProjectStatusController : BaseController
{
    [HttpPost]
    [Authorize(Roles = "Admin,Secretary")]
    public async Task<ActionResult<Result<Guid>>> Create(CreateProjectStatusCommand command)
        => await Mediator.Send(command);
}

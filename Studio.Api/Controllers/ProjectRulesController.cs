using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.ProjectRulesAcceptance.Commands.ProjectRulesAcceptanceCreate;

namespace Studio.Api.Controllers;

public class ProjectRulesController : BaseController
{
    [HttpPost]
    [AllowAnonymous] // customer accepts rules from the public link (ProjectRules.aspx)
    public async Task<ActionResult<Result>> Create(ProjectRulesAcceptanceCreateCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Roles.Commands.AssignRole;

namespace Studio.Api.Controllers;

public class AssignRoleController : BaseController
{
    [HttpPost]
    //Authorize("DesignSupervisor")
    public async Task<ActionResult<Result>> Assign([FromBody] AssignRoleCommand assignRoleCommand,
        CancellationToken cancellationToken = default)
       => await Mediator.Send(assignRoleCommand, cancellationToken);

}

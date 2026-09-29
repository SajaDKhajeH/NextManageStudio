using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Roles.Commands.AssignRole;
using Studio.Application.Features.Roles.Query.GetAllRoles;

namespace Studio.Api.Controllers;

public class RoleController : BaseController
{
    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result>> Assign([FromBody] AssignRoleCommand assignRoleCommand,
        CancellationToken ct)
       => await Mediator.Send(assignRoleCommand, ct);

    [HttpGet]
    public async Task<ActionResult<List<GetAllRolesDto>>> GetAllRoles([FromQuery] GetAllRolesQuery query,
        CancellationToken ct)
        => await Mediator.Send(query, ct);
}

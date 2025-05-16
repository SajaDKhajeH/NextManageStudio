using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.Roles.Commands.AssignRole;
using Studio.Application.Features.Roles.Query.GetAllRoles;

namespace Studio.Api.Controllers;

public class RoleController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result>> Assign([FromBody] AssignRoleCommand assignRoleCommand,
        CancellationToken cancellationToken = default)
       => await Mediator.Send(assignRoleCommand, cancellationToken);

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto<byte>>>> GetAllRoles([FromQuery] GetAllRolesQuery query)
        => await Mediator.Send(query);
}

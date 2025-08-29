using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Permissions.Commands.CreatePermission;
using Studio.Application.Features.Permissions.Queries.GetMenus;
using Studio.Application.Features.Permissions.Queries.GetPermissions;

namespace Studio.Api.Controllers;

public class PermissionController : BaseController
{
    [HttpPost]
    [Authorize(Roles = "Admin,Secretary")]
    public async Task<ActionResult<Result>> CreatePermission([FromBody] CreatePermissionCommand command)
     => await Mediator.Send(command);

    [HttpGet]
    [Authorize(Roles = "Admin,Secretary")]
    public async Task<ActionResult<List<PermissionsDto>>> GetPermissions([FromQuery] GetPermissionsQuery command)
       => await Mediator.Send(command);

    [HttpGet]
    [Authorize(Roles = "Admin,Secretary")]
    public async Task<ActionResult<List<MenusDto>>> GetMenus([FromQuery] GetMenusQuery command)
     => await Mediator.Send(command);
}

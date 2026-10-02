using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Permissions.Commands.CreatePermission;
using Studio.Application.Features.Permissions.Queries.GetMenus;
using Studio.Application.Features.Permissions.Queries.GetPermissions;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.AllStaffs)]
public class PermissionController : BaseController
{
    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result>> CreatePermission([FromBody] CreatePermissionCommand command, CancellationToken ct)
     => await Mediator.Send(command, ct);

    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<PermissionsDto>>> GetPermissions([FromQuery] GetPermissionsQuery command, CancellationToken ct)
       => await Mediator.Send(command, ct);

    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.AllStaffs)]
    public async Task<ActionResult<List<MenusDto>>> GetMenus([FromQuery] GetMenusQuery command, CancellationToken ct)
     => await Mediator.Send(command, ct);
}

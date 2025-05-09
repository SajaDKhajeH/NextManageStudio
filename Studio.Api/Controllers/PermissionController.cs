using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Permissions.Commands.CreatePermission;

namespace Studio.Api.Controllers;

[Authorize("Admin")]
[ApiController]
[Route("api/[controller]")]
public class PermissionController : BaseController
{
    [HttpPost("CreatePermission")]
    public async Task<ActionResult<Result>> CreatePermission(CreatePermissionCommand command)
    {
        return await Mediator.Send(command);
    }
}

using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

namespace Studio.Api.Controllers;

public class DataPermissionController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result>> Assign([FromBody] AssignDataPermissionCommand assignDataPermissionCommand, CancellationToken cancellationToken = default)
        => await Mediator.Send(assignDataPermissionCommand, cancellationToken);
}

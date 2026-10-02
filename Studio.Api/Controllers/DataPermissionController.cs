using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

namespace Studio.Api.Controllers;

[Authorize]
public class DataPermissionController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result>> AssignDesignerSteps([FromBody] AssignDataPermissionCommand assignDataPermissionCommand, CancellationToken ct)
    {
        assignDataPermissionCommand.Category = Domain.Enums.DataPermissionCategories.DesignerSteps;
        return await Mediator.Send(assignDataPermissionCommand, ct);
    }
    [HttpPost]
    public async Task<ActionResult<Result>> AssignAlbumSteps([FromBody] AssignDataPermissionCommand assignDataPermissionCommand, CancellationToken ct)
    {
        assignDataPermissionCommand.Category = Domain.Enums.DataPermissionCategories.AlbumSteps;
        return await Mediator.Send(assignDataPermissionCommand, ct);
    }
    [HttpPost]
    public async Task<ActionResult<Result>> AssignEditorSteps([FromBody] AssignDataPermissionCommand assignDataPermissionCommand, CancellationToken ct)
    {
        assignDataPermissionCommand.Category = Domain.Enums.DataPermissionCategories.EditorSteps;
        return await Mediator.Send(assignDataPermissionCommand, ct);
    }
    [HttpPost]
    public async Task<ActionResult<Result>> AssignProjectTypes([FromBody] AssignDataPermissionCommand assignDataPermissionCommand, CancellationToken ct)
    {
        assignDataPermissionCommand.Category = Domain.Enums.DataPermissionCategories.ProjectType;
        return await Mediator.Send(assignDataPermissionCommand, ct);
    }
    [HttpPost]
    public async Task<ActionResult<Result>> AssignProjectStatus([FromBody] AssignDataPermissionCommand assignDataPermissionCommand, CancellationToken ct)
    {
        assignDataPermissionCommand.Category = Domain.Enums.DataPermissionCategories.ProjectStatus;
        return await Mediator.Send(assignDataPermissionCommand, ct);
    }
}

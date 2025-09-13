using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.UploadFiles.Commands;
using Swashbuckle.AspNetCore.Annotations;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class UploadController : BaseController
{
    [HttpPost]
    [SwaggerIgnore]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<Result>> Create([FromForm] IFormFile file, CancellationToken ct)
    {
        var command = new UploadFileCommand(file.FileName, file.OpenReadStream());
        return await Mediator.Send(command, ct);
    }

}
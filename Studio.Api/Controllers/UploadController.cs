using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.UploadFiles.Commands;
using Swashbuckle.AspNetCore.Annotations;

namespace Studio.Api.Controllers;


public class UploadController : BaseController
{
    //[HttpPost]
    //[SwaggerIgnore]
    //[Consumes("multipart/form-data")]
    //[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    //public async Task<ActionResult<Result<long>>> Create([FromForm] IFormFile file, CancellationToken ct)
    //{
    //    var command = new UploadFileCommand(file.FileName, null, file.OpenReadStream());
    //    return await Mediator.Send(command, ct);
    //}
    [HttpPost]
    [SwaggerIgnore]
    [Consumes("multipart/form-data")]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<long>>> CreateForProject([FromForm] IFormFile file, [FromQuery] long projectId, CancellationToken ct)
    {
        string uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        string path = $"projects/{projectId}/photos/{uniqueFileName}";
        var command = new UploadFileCommand(file.FileName, path, file.OpenReadStream());
        return await Mediator.Send(command, ct);
    }
}
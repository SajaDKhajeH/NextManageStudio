using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.UploadFiles.Commands;
using Studio.Domain.Entities.Projects;
using Swashbuckle.AspNetCore.Annotations;

namespace Studio.Api.Controllers;


public class UploadController(IStudioUnitOfWork uow) : BaseController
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
    public async Task<ActionResult<Result<long>>> CreateForProject(
        [FromForm] IFormFile file,
        [FromForm] long workerId,
        [FromForm] string code,
        [FromForm] string? desc,
        [FromQuery] long projectId,
        CancellationToken ct)
    {
        string uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        string path = $"projects/{projectId}/photos/{uniqueFileName}";
        var command = new UploadFileCommand(file.FileName, path, file.OpenReadStream());
        var result = await Mediator.Send(command, ct);

        if (!result.Success)
        {
            return result;
        }

        var projectFile = new ProjectFile
        {
            ProjectId = projectId,
            ProjectFileType = Domain.Enums.ProjectFileTypes.Picture,
            Description = desc ?? "",
            Title = code,
            WorkerId = workerId,
            FileId = result.Data
        };

        uow.ProjectFiles.Add(projectFile);

        var submit = await uow.SaveChangesAsync(ct);
        if (!submit.Success)
        {
            return Result<long>.Failed(submit.Message);
        }

        return result;
    }
}
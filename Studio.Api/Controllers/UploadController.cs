using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Studio.Api.Constants;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.UploadFiles.Commands;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Repositories;
using Studio.Shared.Constants;
using Swashbuckle.AspNetCore.Annotations;

namespace Studio.Api.Controllers;


public class UploadController(IStudioUnitOfWork uow, ISettingRepo settingRepo) : BaseController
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
        var canUpload = await CanUploadAsync(file.Length, ct);
        if (!canUpload.Success)
        {
            return Result<long>.Failed(canUpload.Message);
        }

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
    [HttpPost]
    [SwaggerIgnore]
    [Consumes("multipart/form-data")]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<long>>> CreateDesignerPhotoForProject(
    [FromForm] IFormFile file,
    [FromQuery] long projectFileId,
    CancellationToken ct)
    {
        var canUpload = await CanUploadAsync(file.Length, ct);
        if (!canUpload.Success)
        {
            return Result<long>.Failed(canUpload.Message);
        }

        var projectFile = await uow.ProjectFiles
            .Where(x => x.Id == projectFileId)
            .SingleOrDefaultAsync(ct);

        if (projectFile == null)
        {
            return Result<long>.Failed("شناسه معتبر نیست!");
        }

        string uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        string path = $"projects/{projectFile.ProjectId}/photos/designer/{uniqueFileName}";
        var command = new UploadFileCommand(file.FileName, path, file.OpenReadStream());
        var result = await Mediator.Send(command, ct);

        if (!result.Success)
        {
            return result;
        }

        projectFile.WorkerFileId = result.Data;

        var submit = await uow.SaveChangesAsync(ct);
        if (!submit.Success)
        {
            return Result<long>.Failed(submit.Message);
        }

        return result;
    }

    private async Task<Result> CanUploadAsync(long length, CancellationToken ct)
    {
        //file extention checks in command validator

        var uploadedLength = await uow.Files
            .Where(x => x.IsUploaded)
            .SumAsync(x => x.Size, ct);

        var val = await settingRepo.GetSettingAsync(SettingKeys.FTPCapacity, ct);
        long capacity;
        long.TryParse(val, out capacity);
        if (capacity < (uploadedLength + length))
        {
            string msg = string.Format(Messages.FtpCapacityFull, (capacity / 1024 / 1024) + "MB");
            return Result.Failed(msg);
        }

        return Result.Ok();
    }
}
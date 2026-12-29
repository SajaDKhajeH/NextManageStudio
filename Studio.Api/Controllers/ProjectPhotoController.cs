using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.ProjectPhotos;

namespace Studio.Api.Controllers;

/// <summary>Light photos of a project for the customer to approve. Images leave only through <see cref="Image"/>.</summary>
[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class ProjectPhotoController : BaseController
{
    private const int MaxRequestBytes = ProjectPhotoRules.MaxPhotoBytesLimit + ProjectPhotoRules.MaxThumbBytes + 64 * 1024;

    public sealed class UploadForm
    {
        public long ProjectId { get; set; }
        public bool Replace { get; set; }
        /// <summary>The original file name; the photo's code comes from it.</summary>
        public string? FileName { get; set; }
        public IFormFile? Photo { get; set; }
        public IFormFile? Thumb { get; set; }
    }

    [HttpGet]
    public async Task<ActionResult<Result<ProjectPhotosDto>>> List([FromQuery] long projectId, CancellationToken ct)
        => await Mediator.Send(new GetProjectPhotosQuery(projectId), ct);

    [HttpGet]
    public async Task<IActionResult> Image([FromQuery] long id, [FromQuery] bool full, CancellationToken ct)
        => this.PhotoFile(await Mediator.Send(new GetProjectPhotoImageQuery(id, full), ct));

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ActionResult<Result<ProjectPhotoDto>>> Upload([FromForm] UploadForm form, CancellationToken ct)
        => await Mediator.Send(new UploadProjectPhotoCommand(form.ProjectId, form.FileName!, form.Replace,
            await BytesAsync(form.Photo, ct), await BytesAsync(form.Thumb, ct)), ct);

    [HttpPost]
    public async Task<ActionResult<Result>> Delete(DeleteProjectPhotosCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    private static async Task<byte[]> BytesAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null)
            return [];
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }
}

internal static class PhotoFileResult
{
    /// <summary>Never kept by a browser or a proxy: the right to see the photo can end (logout, debt).</summary>
    public static IActionResult PhotoFile(this ControllerBase controller, byte[]? content)
    {
        if (content is null)
            return controller.NotFound();
        controller.Response.Headers.CacheControl = "private, no-store";
        controller.Response.Headers.XContentTypeOptions = "nosniff";
        return controller.File(content, "image/jpeg");
    }
}

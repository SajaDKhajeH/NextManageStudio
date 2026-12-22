using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Application.Common;
using Studio.Application.Features.Help;
using Studio.Domain.Entities.Help;

namespace Studio.Api.Controllers;

/// <summary>
/// In-app tutorials. Platform-wide content (same for every studio): any signed-in staff user reads the published version; only a
/// platform admin (<see cref="StudioPolicies.PlatformAdmin"/>) edits, publishes, restores, uploads images or imports/exports.
/// Studio admins have no access to the write side.
/// </summary>
public class HelpController : BaseController
{
    // ---- Readers: staff read staff tutorials, platform admins the admin-panel ones, customers the customer-panel ones ----

    [HttpGet, Authorize(Policy = StudioPolicies.HelpReader)]
    public async Task<ActionResult<Result<List<HelpTocItemDto>>>> Toc(CancellationToken ct)
        => await Mediator.Send(new GetHelpTocQuery(StudioPolicies.HelpAudienceOf(User)), ct);

    [HttpGet, Authorize(Policy = StudioPolicies.HelpReader)]
    public async Task<ActionResult<Result<HelpPageDto>>> Page([FromQuery] GetHelpPageQuery query, CancellationToken ct)
    {
        query.Audience = StudioPolicies.HelpAudienceOf(User); // never taken from the request
        return await Mediator.Send(query, ct);
    }

    [HttpGet, Authorize(Policy = StudioPolicies.HelpReader)]
    public async Task<ActionResult<Result<List<HelpSearchHitDto>>>> Search([FromQuery] SearchHelpQuery query, CancellationToken ct)
    {
        query.Audience = StudioPolicies.HelpAudienceOf(User);
        return await Mediator.Send(query, ct);
    }

    /// <summary>Screenshot bytes. Authenticated like every other call; the client fetches it as a blob (an img tag cannot send the token).</summary>
    [HttpGet, Authorize(Policy = StudioPolicies.HelpReader)]
    public async Task<IActionResult> Image([FromQuery] Guid key, CancellationToken ct)
    {
        var r = await Mediator.Send(new GetHelpImageQuery(key), ct);
        if (!r.Success)
            return NotFound();
        Response.Headers.CacheControl = "private, max-age=86400";
        return File(r.Data.Data, r.Data.ContentType);
    }

    // ---- Platform admin only ----

    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<List<HelpAdminRowDto>>>> AdminList(CancellationToken ct)
        => await Mediator.Send(new GetHelpAdminListQuery(), ct);

    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<HelpEditorDto>>> Editor([FromQuery] GetHelpEditorQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPut, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<int>>> SaveDraft([FromBody] SaveHelpDraftCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<int>>> Publish([FromBody] PublishHelpPageCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<int>>> Restore([FromBody] RestoreHelpVersionCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> Reorder([FromBody] ReorderHelpPagesCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin), Consumes("multipart/form-data")]
    public async Task<ActionResult<Result<string>>> UploadImage([FromForm] IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            return Result<string>.Invalid("فایل خالی است");
        if (file.Length > HelpImage.MaxBytes)
            return Result<string>.Invalid("حجم تصویر بیش از ۲ مگابایت است");
        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);
        return await Mediator.Send(new UploadHelpImageCommand(file.FileName, ms.ToArray()), ct);
    }

    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<HelpExportFile>>> Export(CancellationToken ct)
        => await Mediator.Send(new ExportHelpQuery(), ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin), RequestSizeLimit(40 * 1024 * 1024)]
    public async Task<ActionResult<Result<ImportHelpSummary>>> Import([FromBody] ImportHelpCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
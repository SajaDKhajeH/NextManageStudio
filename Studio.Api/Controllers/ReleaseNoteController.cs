using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Authorization;
using Studio.Api.Extensions;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.ReleaseNotes.Commands.IngestReleaseNotes;
using Studio.Application.Features.ReleaseNotes.Commands.MergeReleaseNoteItems;
using Studio.Application.Features.ReleaseNotes.Commands.SetReleaseNoteStatus;
using Studio.Application.Features.ReleaseNotes.Commands.UpdateReleaseNoteItem;
using Studio.Application.Features.ReleaseNotes.Queries.GetManagedReleaseNotes;
using Studio.Application.Features.ReleaseNotes.Queries.GetPublishedReleaseNotes;
using Studio.Application.Features.ReleaseNotes.Queries.GetReleaseNoteWatermark;
using Studio.Shared.Attributes;

namespace Studio.Api.Controllers;

/// <summary>
/// Platform-wide release notes: written by CI as drafts, edited and published by a platform admin, read by all staff.
/// </summary>
public class ReleaseNoteController : BaseController
{
    [HttpGet, AllowAnonymous, AllowAnonymousTenant, ReleaseNotesCiKey, EnableRateLimiting(RateLimitPolicies.ReleaseNotesCi)]
    public async Task<ActionResult<Result<ReleaseNoteWatermarkDto>>> Watermark([FromQuery] string repo, CancellationToken ct)
        => await Mediator.Send(new GetReleaseNoteWatermarkQuery(repo), ct);

    [HttpPost, AllowAnonymous, AllowAnonymousTenant, ReleaseNotesCiKey, EnableRateLimiting(RateLimitPolicies.ReleaseNotesCi)]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<ActionResult<Result<int>>> Ingest([FromBody] IngestReleaseNotesCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<Result<PublishedReleaseNotesDto>>> Published([FromQuery] GetPublishedReleaseNotesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>Lets the page decide whether to show the editor link (UX only; the editor actions enforce the policy).</summary>
    [HttpGet]
    public async Task<ActionResult<Result<bool>>> CanManage([FromServices] IAuthorizationService authorization)
        => Result<bool>.Ok((await authorization.AuthorizeAsync(User, StudioPolicies.PlatformAdmin)).Succeeded);

    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<ManagedReleaseNotesDto>>> Manage([FromQuery] GetManagedReleaseNotesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPut, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> Item([FromBody] UpdateReleaseNoteItemCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> SetStatus([FromBody] SetReleaseNoteStatusCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> Merge([FromBody] MergeReleaseNoteItemsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Application.Common;
using Studio.Application.Features.ReleaseNotes.Commands.CreateReleaseNoteItem;
using Studio.Application.Features.ReleaseNotes.Commands.SetReleaseNoteStatus;
using Studio.Application.Features.ReleaseNotes.Commands.UpdateReleaseNoteItem;
using Studio.Application.Features.ReleaseNotes.Queries.GetManagedReleaseNotes;
using Studio.Application.Features.ReleaseNotes.Queries.GetPublishedReleaseNotes;

namespace Studio.Api.Controllers;

/// <summary>Platform-wide release notes: written and published by a platform admin, read by all staff.</summary>
public class ReleaseNoteController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<PublishedReleaseNotesDto>>> Published([FromQuery] GetPublishedReleaseNotesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<ManagedReleaseNotesDto>>> Manage([FromQuery] GetManagedReleaseNotesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<int>>> Create([FromBody] CreateReleaseNoteItemCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPut, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> Item([FromBody] UpdateReleaseNoteItemCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> SetStatus([FromBody] SetReleaseNoteStatusCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}

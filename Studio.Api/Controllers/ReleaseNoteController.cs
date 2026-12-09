using Microsoft.AspNetCore.Authorization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Studio.Api.Extensions;
using Studio.Application.Features.ReleaseNotes.Sync;
using Studio.Shared.Attributes;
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

    /// <summary>For the admin page: on production the notes come from stage and cannot be edited here.</summary>
    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public ActionResult<Result<ReleaseNoteSyncMode>> Mode([FromServices] IOptions<ReleaseNoteSyncOptions> options)
        => Result<ReleaseNoteSyncMode>.Ok(new ReleaseNoteSyncMode(options.Value.IsReplica, options.Value.CanExport));

    /// <summary>
    /// Stage → production. Called by the production server with the shared sync key (no login, no tenant). Answers 404 unless this
    /// environment is configured as the master, and 401 for a missing or wrong key.
    /// </summary>
    [HttpGet, AllowAnonymous, AllowAnonymousTenant, EnableRateLimiting(RateLimitPolicies.ReleaseSync)]
    public async Task<ActionResult<Result<List<ReleaseNoteSyncItem>>>> Export([FromServices] IOptions<ReleaseNoteSyncOptions> options, CancellationToken ct)
    {
        if (!options.Value.CanExport)
            return NotFound();
        if (!SameKey(Request.Headers[ReleaseNoteSyncOptions.KeyHeaderName].ToString(), options.Value.SyncKey))
            return Unauthorized();
        return await Mediator.Send(new ExportReleaseNotesQuery(), ct);
    }

    /// <summary>Production: copy the reviewed notes from stage now.</summary>
    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<ReleaseNoteSyncSummary>>> Sync(CancellationToken ct)
        => await Mediator.Send(new SyncReleaseNotesCommand(), ct);

    // Hashing first gives both sides the same length, so the comparison time does not reveal the key.
    private static bool SameKey(string given, string expected)
        => CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(given ?? "")), SHA256.HashData(Encoding.UTF8.GetBytes(expected)));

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

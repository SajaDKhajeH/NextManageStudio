using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Tracks.Commands.CreateTrack;
using Studio.Application.Features.Tracks.Commands.CreateTrackDetail;
using Studio.Application.Features.Tracks.Commands.DeleteTrack;
using Studio.Application.Features.Tracks.Commands.DeleteTrackDetail;
using Studio.Application.Features.Tracks.Commands.EditTrackDetail;
using Studio.Application.Features.Tracks.Commands.FinishedTrack;
using Studio.Application.Features.Tracks.Queries.GetMyFollowupsForCurrentUser;
using Studio.Application.Features.Tracks.Queries.GetOpenTrackListByFamilyId;
using Studio.Application.Features.Tracks.Queries.GetTrackDetailByTrackId;
using Studio.Application.Features.Tracks.Queries.GetTrackDetailForEdit;
using Studio.Application.Features.Tracks.Queries.GetTrackGrid;
using Studio.Application.Features.Tracks.Queries.GetTrackManageGrid;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.AllStaffs)]
public class TrackController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<List<OpenTrackRowDto>>>> OpenTrackList_ByFamilyId(GetOpenTrackListByFamilyIdQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<ActionResult<Result<List<TrackDetailRowDto>>>> TrackDetail_ByTrackId(GetTrackDetailByTrackIdQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<ActionResult<Result<long>>> CreateTrack(CreateTrackCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result<TrackDetailEditDto>>> TrackDetailInfo_ForEdit(GetTrackDetailForEditQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> CreateTrackDetail(CreateTrackDetailCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> EditTrackDetail(EditTrackDetailCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> TrackDetailDelete(DeleteTrackDetailCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> FinishedTrack(FinishedTrackCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result<List<MyFollowupItemDto>>>> MyFollowupsForCurrentUser(GetMyFollowupsForCurrentUserQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<ActionResult<PaginatedResultDto<TrackRowDto>>> ForGrid(GetTrackGridQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> TrackDelete(DeleteTrackCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Global, filterable, server-paged case list of the ManageTracking page (GET /Track/ManageGrid).</summary>
    [HttpGet]
    public async Task<ActionResult<Result<PaginatedResultDto<TrackManageRowDto>>>> ManageGrid([FromQuery] GetTrackManageGridQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>Deletes a whole tracking case (POST /Track/ManageDelete). Admin and Secretary only; <c>TrackDelete</c> stays unchanged for Follow.aspx.</summary>
    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result>> ManageDelete(DeleteTrackCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}

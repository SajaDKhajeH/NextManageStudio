using Microsoft.AspNetCore.Authorization;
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
}

using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.MyDesk;

namespace Studio.Api.Controllers;

/// <summary>
/// The only page of a photographer or videographer (<c>MyDesk.aspx</c>). Always the signed-in person's own work: no
/// action takes a user id.
/// </summary>
[Authorize(Roles = AuthRolesConstants.FieldTeam)]
public class MyDeskController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<MyDeskWeekDto>>> Week([FromQuery] GetMyDeskWeekQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<MyDeskFollowupDto>>>> Followups(CancellationToken ct)
        => await Mediator.Send(new GetMyDeskFollowupsQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<MyDeskFollowupDetailDto>>> Followup([FromQuery] long trackId, CancellationToken ct)
        => await Mediator.Send(new GetMyDeskFollowupQuery(trackId), ct);

    [HttpPost]
    public async Task<ActionResult<Result>> CompleteFollowup([FromBody] CompleteMyFollowupCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}

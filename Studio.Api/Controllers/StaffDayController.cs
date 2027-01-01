using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.StaffDay;
using Studio.Shared.Constants;

namespace Studio.Api.Controllers;

/// <summary>«کار پرسنل»: what every staff member did on one day, with the values before and after of what they changed. The Admin's alone.</summary>
[Authorize(Policy = StudioPolicies.Admin)]
public class StaffDayController : BaseController
{
    /// <param name="date">Jalali day; empty = today.</param>
    /// <param name="roleId">Only the people with this role.</param>
    [HttpGet]
    public async Task<ActionResult<Result<StaffDayDto>>> Get([FromQuery] string date, [FromQuery] int? roleId, CancellationToken ct)
        => await Mediator.Send(new GetStaffDayQuery(date, roleId), ct);
}

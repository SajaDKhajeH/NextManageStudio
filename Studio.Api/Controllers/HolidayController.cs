using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Holidays;
using Studio.Application.Features.Holidays.Commands.CreateHoliday;
using Studio.Application.Features.Holidays.Commands.DeleteHoliday;
using Studio.Application.Features.Holidays.Queries.GetHolidays;
using Studio.Application.Features.Holidays.Queries.GetOfficialHolidays;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class HolidayController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<long>>> Create(CreateHolidayCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new DeleteHolidayCommand(id), ct);

    [HttpGet]
    public async Task<ActionResult<List<HolidayDto>>> GetAll(CancellationToken ct)
        => await Mediator.Send(new GetHolidaysQuery(), ct);

    /// <summary>Iran's official holidays, the same for every studio; display only, closes no day.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OfficialHoliday>>> Official(CancellationToken ct)
        => Ok(await Mediator.Send(new GetOfficialHolidaysQuery(), ct));
}

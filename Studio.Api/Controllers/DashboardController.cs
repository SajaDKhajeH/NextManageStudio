using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Dashboard.Queries.GetDayCounts;
using Studio.Application.Features.Dashboard.Queries.GetDaySchedules;
using Studio.Application.Features.Dashboard.Queries.GetHallsByLocation;
using Studio.Application.Features.Dashboard.Queries.GetLocationsWithCounts;

namespace Studio.Api.Controllers;

public class DashboardController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<List<LocationWithCountDto>>> Locations([FromQuery] List<string> dates, CancellationToken ct)
        => await Mediator.Send(new GetLocationsWithCountsQuery(dates), ct);

    [HttpGet]
    public async Task<ActionResult<List<HallDto>>> Halls([FromQuery] long locationId, CancellationToken ct)
        => await Mediator.Send(new GetHallsByLocationQuery(locationId), ct);

    [HttpGet]
    public async Task<ActionResult<List<DayCountDto>>> DayCounts(
        [FromQuery] long hallId, [FromQuery] List<string> dates, CancellationToken ct)
        => await Mediator.Send(new GetDayCountsQuery(hallId, dates), ct);

    [HttpGet]
    public async Task<ActionResult<Result<DayScheduleDto>>> DaySchedules(
        [FromQuery] long hallId, [FromQuery] string date, [FromQuery] bool includeCanceled, CancellationToken ct)
        => await Mediator.Send(new GetDaySchedulesQuery(hallId, date, includeCanceled), ct);

    [HttpGet]
    public async Task<ActionResult<List<GetScheduleFamilyInfoDto>>> GetScheduleFamilyInfo([FromQuery] GetScheduleFamilyInfoQuery query, CancellationToken ct)
            => await Mediator.Send(query, ct);
}

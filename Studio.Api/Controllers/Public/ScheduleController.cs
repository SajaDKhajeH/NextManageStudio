using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Schedules.Commands.CreateApointment;
using Studio.Application.Features.Schedules.Queries.GetAppointments;

namespace Studio.Api.Controllers.Public;

public class ScheduleController : PublicBaseController
{
    [HttpPost("appointments")]
    public async Task<ActionResult<Result>> Create(
        [FromBody] CreateApointmentCommand query,
        CancellationToken ct)
            => await Mediator.Send(query, ct);

    [HttpGet("appointments")]
    public async Task<ActionResult<Result<List<GetAppointmentsDto>>>> GetAppointments(
        [FromQuery] GetAppointmentsQuery query,
        CancellationToken ct)
            => await Mediator.Send(query, ct);

}
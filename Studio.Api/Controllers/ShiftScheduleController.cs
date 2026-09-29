using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.ShiftSchedules.Commands;
using Studio.Application.Features.ShiftSchedules.Dtos;
using Studio.Application.Features.ShiftSchedules.Queries;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class ShiftScheduleController : BaseController
{
    [HttpGet]
    public async Task<Result<List<WorkDayScheduleDto>>> GetMonthSchedule([FromQuery] GetMonthScheduleQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<Result> SaveMonthSchedule(SaveMonthScheduleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}

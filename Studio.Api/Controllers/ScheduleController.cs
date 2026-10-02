using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Dashboard.Queries.GetLocationsWithCounts;
using Studio.Application.Features.Schedules.Commands.CancelSchedule;
using Studio.Application.Features.Schedules.Commands.CancelScheduleDepositNotif;
using Studio.Application.Features.Schedules.Commands.CreateSchedule;
using Studio.Application.Features.Schedules.Commands.DeleteSchedule;
using Studio.Application.Features.Schedules.Commands.UpdateSchedule;
using Studio.Application.Features.Schedules.Queries.GetAllSchedules;
using Studio.Application.Features.Schedules.Queries.GetAllSchedulesOfProject;
using Studio.Application.Features.Schedules.Queries.GetScheduleDepositState;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class ScheduleController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<long>>> Create(CreateScheduleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPut]
    public async Task<ActionResult<Result<long>>> Update(UpdateScheduleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPatch]
    public async Task<ActionResult<Result<long>>> Cancel(CancelScheduleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpDelete]
    public async Task<ActionResult<Result<DeleteCommandDto>>> Delete([FromQuery] DeleteScheduleCommand command, CancellationToken ct)
       => await Mediator.Send(command, ct);
    [HttpGet]
    public async Task<ActionResult<List<SchedulesViewModel>>> GetAllSchedules([FromQuery] GetAllSchedulesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<List<SchedulesOfProjectViewModel>>> SchedulesOfProject([FromQuery] GetAllSchedulesOfProjectQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<Result<GetScheduleDepositStateDto>>> GetScheduleDepositState([FromQuery] GetScheduleDepositStateQuery command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPatch]
    public async Task<ActionResult<Result>> CancelScheduleDepositNotif(CancelScheduleDepositNotifCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);


}
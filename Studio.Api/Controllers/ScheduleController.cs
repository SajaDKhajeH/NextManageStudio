using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Schedules.Commands.CancelSchedule;
using Studio.Application.Features.Schedules.Commands.CreateSchedule;
using Studio.Application.Features.Schedules.Commands.DeleteSchedule;
using Studio.Application.Features.Schedules.Commands.UpdateSchedule;
using Studio.Application.Features.Schedules.Queries.GetAllSchedules;
using Studio.Application.Features.Schedules.Queries.GetAllSchedulesOfProject;

namespace Studio.Api.Controllers
{
    [Authorize(Roles = "Admin,Secretary")]
    public class ScheduleController : BaseController
    {
        [HttpPost]
        public async Task<ActionResult<Result<Guid>>> Create(CreateScheduleCommand command)
            => await Mediator.Send(command);
        [HttpPut]
        public async Task<ActionResult<Result<Guid>>> Update(UpdateScheduleCommand command)
            => await Mediator.Send(command);
        [HttpPatch]
        public async Task<ActionResult<Result<Guid>>> Cancel(CancelScheduleCommand command)
            => await Mediator.Send(command);
        [HttpDelete]
        public async Task<ActionResult<Result<DeleteCommandDto>>> Delete([FromQuery] DeleteScheduleCommand command)
           => await Mediator.Send(command);
        [HttpGet]
        public async Task<ActionResult<List<SchedulesViewModel>>> GetAllSchedules([FromQuery] GetAllSchedulesQuery query)
            => await Mediator.Send(query);
        [HttpGet]
        public async Task<ActionResult<List<SchedulesOfProjectViewModel>>> SchedulesOfProject([FromQuery] GetAllSchedulesOfProjectQuery query)
            => await Mediator.Send(query);
    }
}

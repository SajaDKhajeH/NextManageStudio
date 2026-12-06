using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.NotificationSchedules.Commands.DeleteNotificationSchedule;
using Studio.Application.Features.NotificationSchedules.Commands.SendNotificationScheduleNow;
using Studio.Application.Features.NotificationSchedules.Queries.GetNotificationSchedulePreview;
using Studio.Application.Features.NotificationSchedules.Queries.GetNotificationSchedules;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class NotificationScheduleController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetNotificationSchedulesDto>>> GetNotificationSchedules(
        [FromQuery] GetNotificationSchedulesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<NotificationSchedulePreviewDto>>> GetPreview(
        [FromQuery] GetNotificationSchedulePreviewQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> SendNow([FromBody] SendNotificationScheduleNowCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeleteNotificationScheduleCommand command,
        CancellationToken ct)
        => await Mediator.Send(command, ct);
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Notification.Commands.CreatePaymentNotification;
using Studio.Application.Features.Notification.Queries.GetNotifications;
using Studio.Application.Features.Notification.Queries.GetNotificationSchedules;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class NotificationController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result>> Create(CreatePaymentNotificationCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetNotificationsDto>>> GetNotifications(
        [FromQuery] GetNotificationsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetNotificationSchedulesDto>>> GetNotificationSchedules(
        [FromQuery] GetNotificationSchedulesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}
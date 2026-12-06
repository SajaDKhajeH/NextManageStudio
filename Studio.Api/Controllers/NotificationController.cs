using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Notification.Commands.CreateNotification;
using Studio.Application.Features.Notification.Commands.CreatePaymentNotification;
using Studio.Application.Features.Notification.Commands.DeleteNotification;
using Studio.Application.Features.Notification.Commands.RetrySendNotification;
using Studio.Application.Features.Notification.Queries.GetNotifications;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class NotificationController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result>> Create(CreatePaymentNotificationCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> CreateGeneral(CreateNotificationCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result<List<Result>>>> RetrySend(RetrySendNotificationCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new DeleteNotificationCommand(id), ct);

    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetNotificationsDto>>> GetNotifications(
        [FromQuery] GetNotificationsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}
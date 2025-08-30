using Microsoft.AspNetCore.Mvc;
using Studio.Application.Features.Notification.Queries.GetNotifications;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class NotificationController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetNotificationsDto>>> GetNotifications([FromQuery] GetNotificationsQuery query,CancellationToken ct)
        => await Mediator.Send(query, ct);
}

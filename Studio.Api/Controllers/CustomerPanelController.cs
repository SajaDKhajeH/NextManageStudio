using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Authentication.CustomerSessions;
using Studio.Application.Features.CustomerPanel;
using Studio.Application.Features.ProjectPhotos;

namespace Studio.Api.Controllers;

/// <summary>
/// The customer's own panel (<c>Panels/Customer/CustomerPanel.aspx</c>). The family always comes from the token, never
/// from the request.
/// </summary>
[Authorize(Policy = StudioPolicies.Customer)]
public class CustomerPanelController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<CustomerPanelDto>>> Overview(CancellationToken ct)
        => await Mediator.Send(new GetCustomerPanelQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<CustomerProjectPhotosDto>>>> Photos(CancellationToken ct)
        => await Mediator.Send(new GetCustomerPhotosQuery(), ct);

    [HttpGet]
    public async Task<IActionResult> Photo([FromQuery] long id, [FromQuery] bool full, CancellationToken ct)
        => this.PhotoFile(await Mediator.Send(new GetCustomerPhotoImageQuery(id, full), ct));

    [HttpPost]
    public async Task<ActionResult<Result>> PhotoDecisions(SavePhotoDecisionsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> Logout(CancellationToken ct)
        => await Mediator.Send(new CustomerLogoutCommand(), ct);
}

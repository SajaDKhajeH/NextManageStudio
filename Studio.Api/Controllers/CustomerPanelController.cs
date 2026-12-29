using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Authentication.CustomerSessions;
using Studio.Application.Features.CustomerPanel;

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

    [HttpPost]
    public async Task<ActionResult<Result>> Logout(CancellationToken ct)
        => await Mediator.Send(new CustomerLogoutCommand(), ct);
}

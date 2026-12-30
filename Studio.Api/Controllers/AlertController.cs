using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Alerts.Commands;
using Studio.Application.Features.Alerts.Queries;

namespace Studio.Api.Controllers;

/// <summary>
/// Alert Center V2. The role gate here only keeps customers out; the handlers do the real checks
/// (a designer or editor sees the alerts of their own work only; page permission «مرکز هشدارها» to view/act, «مدیریت قوانین و تنظیمات هشدار» to manage; Admin always).
/// </summary>
[Authorize(Roles = AuthRolesConstants.AllStaffs)]
public class AlertController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<AlertSummaryDto>>> Summary(CancellationToken ct)
        => await Mediator.Send(new GetAlertSummaryQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<AlertWorkspaceDto>>> Workspace([FromQuery] GetAlertWorkspaceQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<AlertLookupsDto>>> Lookups(CancellationToken ct)
        => await Mediator.Send(new GetAlertLookupsQuery(), ct);

    [HttpPost]
    public async Task<ActionResult<Result<AlertRuleDto>>> SaveRule(SaveRuleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPut]
    public async Task<ActionResult<Result<AlertSettingsDto>>> SaveSettings(SaveSettingsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> Action(AlertActionCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}

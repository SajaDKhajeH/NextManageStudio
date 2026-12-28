using Microsoft.AspNetCore.Mvc;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.StaffPay;
using Studio.Shared.Constants;

namespace Studio.Api.Controllers;

/// <summary>Staff pay: the rates and the trial account of a month. The Admin's alone, for studios that have the feature.</summary>
[Authorize(Policy = StudioPolicies.Admin)]
[RequireTenantFeature(TenantFeatureKeys.StaffPay)]
public class StaffPayController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<StaffPayRatesDto>>> Rates(CancellationToken ct) => await Mediator.Send(new GetStaffPayRatesQuery(), ct);

    [HttpPost]
    public async Task<ActionResult<Result>> SaveSettings(SaveStaffPaySettingsCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> SaveRule(SaveStaffPayRuleCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> RemoveRule(RemoveStaffPayRuleCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> SetSalaryRole(SetStaffPaySalaryRoleCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> SaveSalary(SaveStaffPaySalaryCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> RemoveSalary(RemoveStaffPaySalaryCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    /// <summary>What everybody earned in a month, line by line, with the work on its way and the work that cannot be calculated.</summary>
    [HttpGet]
    public async Task<ActionResult<Result<StaffPayMonthDto>>> Month([FromQuery] string month, CancellationToken ct)
        => await Mediator.Send(new GetStaffPayMonthQuery(month), ct);

    [HttpPost]
    public async Task<ActionResult<Result>> SetAmount(SetStaffPayAmountCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> SetQuantity(SetStaffPayQuantityCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<IActionResult> Export(ExportStaffPayMonthQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return result.Success
            ? File(result.Data, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "StaffPay.xlsx")
            : Ok(new Result(false, result.Message) { ErrorType = result.ErrorType });
    }
}

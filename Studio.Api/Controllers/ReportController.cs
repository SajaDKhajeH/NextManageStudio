using Microsoft.AspNetCore.Mvc;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.Reports;
using Studio.Domain.Enums;

namespace Studio.Api.Controllers;

/// <summary>
/// Management reports (ManagementReports.aspx), read-only. Whoever was granted the page sees all of it, wages and names included
/// (owner's decision, 2026-12-30): there is no second access inside it, so none may be added to a single action.
/// </summary>
[Authorize(Policy = StudioPolicies.Staff)]
[RequirePage(Pages.ManagementReports)]
public class ReportController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<ReportOptionsDto>>> Options(CancellationToken ct) => await Mediator.Send(new GetReportOptionsQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<ReportSummaryDto>>> Summary([FromQuery] GetReportSummaryQuery query, CancellationToken ct) => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ReportFinanceDto>>> Finance([FromQuery] GetReportFinanceQuery query, CancellationToken ct) => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ReportProjectsDto>>> Projects([FromQuery] GetReportProjectsQuery query, CancellationToken ct) => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ReportAppointmentsDto>>> Appointments([FromQuery] GetReportAppointmentsQuery query, CancellationToken ct) => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ReportStaffDto>>> Staff([FromQuery] GetReportStaffQuery query, CancellationToken ct) => await Mediator.Send(query, ct);

    /// <summary>One page of the list behind a figure.</summary>
    [HttpGet]
    public async Task<ActionResult<Result<ReportRowsDto>>> Rows([FromQuery] GetReportRowsQuery query, CancellationToken ct) => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ReportProfitDetailDto>>> ProjectProfit([FromQuery] long id, CancellationToken ct) => await Mediator.Send(new GetProjectProfitQuery(id), ct);

    [HttpGet]
    public async Task<IActionResult> Export([FromQuery] ExportReportQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return result.Success
            ? File(result.Data, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Reports.xlsx")
            : Ok(new Result(false, result.Message) { ErrorType = result.ErrorType });
    }
}

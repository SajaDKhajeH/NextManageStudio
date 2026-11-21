using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Reports;
using Studio.Application.Features.Reports.Queries.GetAppointmentsReport;
using Studio.Application.Features.Reports.Queries.GetChequesReport;
using Studio.Application.Features.Reports.Queries.GetExpensesReport;
using Studio.Application.Features.Reports.Queries.GetInvoicesReport;
using Studio.Application.Features.Reports.Queries.GetPaymentsReport;
using Studio.Application.Features.Reports.Queries.GetProductionReport;
using Studio.Application.Features.Reports.Queries.GetReportLookups;
using Studio.Application.Features.Reports.Queries.GetTrackingReport;

namespace Studio.Api.Controllers;

/// <summary>
/// Management reports (ManagementReports.aspx) — read-only. Every report answers <c>Result&lt;ReportPayloadDto&gt;</c> for a
/// Jalali year (+ optional month): keyed KPIs, a trend over the whole period, a category breakdown and one page of rows.
/// Admin + Secretary may read them; the financial ones that the page marks <c>restricted</c> (expenses, cheques) are Admin only.
/// </summary>
[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class ReportController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<ReportPayloadDto>>> Invoices([FromQuery] GetInvoicesReportQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ReportPayloadDto>>> Payments([FromQuery] GetPaymentsReportQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result<ReportPayloadDto>>> Expenses([FromQuery] GetExpensesReportQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ReportPayloadDto>>> Appointments([FromQuery] GetAppointmentsReportQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ReportPayloadDto>>> Production([FromQuery] GetProductionReportQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result<ReportPayloadDto>>> Cheques([FromQuery] GetChequesReportQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ReportPayloadDto>>> Tracking([FromQuery] GetTrackingReportQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>Dynamic filter options of one report (items, users, banks).</summary>
    [HttpGet]
    public async Task<ActionResult<Result<Dictionary<string, List<ReportLookupItemDto>>>>> Lookups([FromQuery] string reportId, CancellationToken ct)
        => await Mediator.Send(new GetReportLookupsQuery(reportId), ct);
}

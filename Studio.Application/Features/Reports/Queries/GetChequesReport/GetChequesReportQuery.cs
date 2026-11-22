namespace Studio.Application.Features.Reports.Queries.GetChequesReport;

/// <summary>
/// «گزارش چک‌ها» (Admin only), by due date. A pending cheque whose due date has passed is reported as «سررسید گذشته» —
/// the same rule the cheque management page applies.
/// </summary>
public sealed class GetChequesReportQuery : ReportQueryBase, IRequest<Result<ReportPayloadDto>>
{
    /// <summary>«در انتظار وصول» | «پاس شده» | «سررسید گذشته» | «برگشت خورده» | «عودت داده شده»; empty = all.</summary>
    public string Status { get; set; }
    /// <summary>Exact bank name as stored on the cheque.</summary>
    public string Bank { get; set; }
}

public sealed class ChequeReportRowDto
{
    public string Customer { get; set; }
    public string ChequeNo { get; set; }
    public string Owner { get; set; }
    public string Bank { get; set; }
    public decimal Amount { get; set; }
    public string DueDate { get; set; }
    public string ChequeStatus { get; set; }
}

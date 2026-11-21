namespace Studio.Application.Features.Reports.Queries.GetProductionReport;

/// <summary>
/// «عملکرد آماده‌سازی»: one row per (project, preparation type) for projects that have an ACTIVE photo / video / album
/// part. Period = the date the project was created. Failed projects are excluded.
/// <para>Stage rules (derived from the project's current step in that pipeline):
/// the project is finished successfully → «تحویل شده»; no step yet → «در انتظار»; the current step is one that needs the
/// customer's agreement → «آماده نمایش»; any other step → «در حال انجام».
/// Due date = the earliest delivery date of the active parts; overdue = due date passed and not delivered.</para>
/// </summary>
public sealed class GetProductionReportQuery : ReportQueryBase, IRequest<Result<ReportPayloadDto>>
{
    /// <summary>«عکس» | «فیلم» | «آلبوم»; empty = all.</summary>
    public string Type { get; set; }
    /// <summary>«در انتظار» | «در حال انجام» | «آماده نمایش» | «تحویل شده»; empty = all.</summary>
    public string Stage { get; set; }
}

public sealed class ProductionReportRowDto
{
    public string Code { get; set; }
    public string Customer { get; set; }
    public string ProductionType { get; set; }
    public string ProductionStage { get; set; }
    public string DueDate { get; set; }
    /// <summary>«بله» / «خیر».</summary>
    public string IsOverdue { get; set; }
    public string Assignee { get; set; }
}

namespace Studio.Application.Features.Reports.Queries.GetTrackingReport;

/// <summary>
/// «گزارش پیگیری‌ها». Period = the date the follow-up case was OPENED. «نتیجه» exists only for closed cases
/// (closed successfully / unsuccessfully), so a result filter implies closed cases.
/// </summary>
public sealed class GetTrackingReportQuery : ReportQueryBase, IRequest<Result<ReportPayloadDto>>
{
    /// <summary>Follow-up type item id (Category TrackType).</summary>
    public long? TypeId { get; set; }
    /// <summary>«باز» | «بسته شده»; empty = all.</summary>
    public string Status { get; set; }
    /// <summary>«موفق» | «ناموفق»; empty = all.</summary>
    public string Result { get; set; }
}

public sealed class TrackingReportRowDto
{
    public string Customer { get; set; }
    public string TrackingType { get; set; }
    public string TrackingStatus { get; set; }
    /// <summary>«موفق» / «ناموفق» for closed cases, null while open.</summary>
    public string Result { get; set; }
    /// <summary>Date of the latest follow-up entry (Jalali), null when none was logged.</summary>
    public string LastDate { get; set; }
    /// <summary>Who logged the latest entry (falls back to who closed the case).</summary>
    public string Assignee { get; set; }
}

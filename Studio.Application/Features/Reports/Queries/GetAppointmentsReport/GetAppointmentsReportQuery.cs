namespace Studio.Application.Features.Reports.Queries.GetAppointmentsReport;

/// <summary>
/// «گزارش نوبت‌ها», by appointment date. The table lists every appointment (cancelled ones are marked); the KPIs, trend
/// and hall split count only appointments that were NOT cancelled — unless the status filter is explicitly «کنسل‌شده».
/// </summary>
public sealed class GetAppointmentsReportQuery : ReportQueryBase, IRequest<Result<ReportPayloadDto>>
{
    /// <summary>Hall item id (Category Hall).</summary>
    public long? HallId { get; set; }
    /// <summary>«ثبت‌شده» | «کنسل‌شده»; empty = all.</summary>
    public string Status { get; set; }
}

public sealed class AppointmentReportRowDto
{
    public string Date { get; set; }
    public string Hall { get; set; }
    public string Customer { get; set; }
    /// <summary>Minutes.</summary>
    public int Duration { get; set; }
    public string AppointmentStatus { get; set; }
    public string Registrar { get; set; }
}

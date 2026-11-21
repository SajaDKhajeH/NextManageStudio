using Studio.Shared.Requests;

namespace Studio.Application.Features.Reports;

/// <summary>
/// What every management report answers with — the shape <c>ManagementReports.aspx</c> consumes
/// (<c>window.StudioReportsAPI.loadReport</c>): KPIs are keyed (the page reads them by key), the trend covers the whole
/// period (not just the current page), the breakdown is the category split, and <see cref="Rows"/> is ONE page of the
/// detail table whose total is <see cref="Total"/>.
/// </summary>
public sealed class ReportPayloadDto
{
    public List<ReportKpiDto> Kpis { get; set; } = [];
    public ReportTrendDto Trend { get; set; } = new();
    public List<ReportBreakdownDto> Breakdown { get; set; } = [];
    /// <summary>One typed row object per report (property names = the page's column keys).</summary>
    public IReadOnlyList<object> Rows { get; set; } = [];
    public int Total { get; set; }
}

public sealed class ReportKpiDto
{
    public string Key { get; set; }
    public decimal Value { get; set; }
}

public sealed class ReportTrendDto
{
    public List<string> Labels { get; set; } = [];
    public List<decimal> Values { get; set; } = [];
    /// <summary>Legend text of the series (e.g. the unit).</summary>
    public string Label { get; set; }
}

public sealed class ReportBreakdownDto
{
    public string Label { get; set; }
    public decimal Value { get; set; }
}

/// <summary>Select-box option for a report filter. <see cref="Value"/> is what the report query expects back.</summary>
public sealed class ReportLookupItemDto
{
    public string Value { get; set; }
    public string Label { get; set; }
}

/// <summary>
/// Common request of every report. <see cref="Year"/> is Jalali; <see cref="Month"/> (1–12, Jalali) is optional — without it
/// the whole year is reported. Paging is 0-based; <see cref="PaginatedRequestBase.SearchText"/> searches the customer / title.
/// </summary>
public abstract class ReportQueryBase : PaginatedRequestBase
{
    public int Year { get; set; }
    public int? Month { get; set; }
}

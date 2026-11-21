namespace Studio.Application.Features.Reports;

/// <summary>A row reduced to what the trend / breakdown need, for tables whose date is a Jalali <c>yyyy/MM/dd</c> string.</summary>
public sealed class JalaliFact
{
    public string Date { get; set; }
    public decimal Value { get; set; }
    public string Category { get; set; }
}

/// <summary>Same, for tables that only have a real (Gregorian) date.</summary>
public sealed class GregorianFact
{
    public DateTime Day { get; set; }
    public decimal Value { get; set; }
    public string Category { get; set; }
}

/// <summary>
/// Server-side grouping for the trend and breakdown of a report. Both read the WHOLE filtered set (never one page) and
/// return at most 12 / 31 / a few dozen groups, so the amount of data crossing the wire is tiny.
/// </summary>
public static class ReportAggregates
{
    public static async Task<ReportTrendDto> TrendAsync(IQueryable<JalaliFact> facts, ReportPeriod period, string label, CancellationToken ct)
    {
        var grouped = period.Daily
            ? await facts.GroupBy(f => f.Date.Substring(8, 2)).Select(g => new { g.Key, Sum = g.Sum(f => f.Value) }).ToListAsync(ct)
            : await facts.GroupBy(f => f.Date.Substring(5, 2)).Select(g => new { g.Key, Sum = g.Sum(f => f.Value) }).ToListAsync(ct);
        return period.BuildTrend(grouped.Select(g => (g.Key, g.Sum)), label);
    }

    public static async Task<ReportTrendDto> TrendAsync(IQueryable<GregorianFact> facts, ReportPeriod period, string label, CancellationToken ct)
    {
        var grouped = await facts.GroupBy(f => f.Day.Date).Select(g => new { Day = g.Key, Sum = g.Sum(f => f.Value) }).ToListAsync(ct);
        return period.BuildTrendFromDays(grouped.Select(g => (g.Day, g.Sum)), label);
    }

    public static async Task<List<ReportBreakdownDto>> BreakdownAsync(IQueryable<JalaliFact> facts, CancellationToken ct)
    {
        var grouped = await facts.GroupBy(f => f.Category).Select(g => new { g.Key, Sum = g.Sum(f => f.Value) }).ToListAsync(ct);
        return ReportPeriod.BuildBreakdown(grouped.Select(g => (g.Key, g.Sum)));
    }

    public static async Task<List<ReportBreakdownDto>> BreakdownAsync(IQueryable<GregorianFact> facts, CancellationToken ct)
    {
        var grouped = await facts.GroupBy(f => f.Category).Select(g => new { g.Key, Sum = g.Sum(f => f.Value) }).ToListAsync(ct);
        return ReportPeriod.BuildBreakdown(grouped.Select(g => (g.Key, g.Sum)));
    }

    public static ReportKpiDto Kpi(string key, decimal value) => new() { Key = key, Value = value };
}

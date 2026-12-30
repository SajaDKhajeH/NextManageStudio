using Studio.Application.Features.Execution;
using Studio.Application.Features.StaffPay;
using Studio.Shared.Extentions;
using System.Globalization;

namespace Studio.Application.Features.Reports;

public static class ReportRules
{
    /// <summary>Longest period of one report.</summary>
    public const int MaxDays = 1100;
    public const int MaxPageSize = 100;
    /// <summary>Rows of one sheet of the Excel file.</summary>
    public const int MaxExportRows = 5000;
    /// <summary>Months of the chart of the summary.</summary>
    public const int ChartMonths = 6;
    /// <summary>Rows a section shows of a longer list; the whole list opens on its own.</summary>
    public const int TopRows = 5;
    /// <summary>Returns and corrections are recorded since this day (the feature did not exist before).</summary>
    public const string ReturnsRecordedSince = "1405/10/08";
    public const string NotSet = "ثبت‌نشده";

    /// <summary>The Persian day it is now in Iran.</summary>
    public static string Today() => ExecutionRules.Day(DateTime.UtcNow);
}

/// <summary>What the figures are compared with.</summary>
public enum ReportCompare : byte { None = 0, Previous = 1, LastYear = 2 }

/// <summary>
/// The days a report covers, both included, as "1405/10/01": the date columns hold this text, so comparing text compares
/// days. Columns with a real time are read through the bounds below.
/// </summary>
public sealed record ReportPeriod(string From, string To)
{
    private static readonly PersianCalendar Calendar = new();
    private static readonly TimeSpan Tehran = TimeSpan.FromMinutes(210);

    /// <summary>For columns the server fills with its own clock (<c>GETDATE()</c>), which runs on Iran's time.</summary>
    public DateTime LocalFrom => From.ToMiladi();
    public DateTime LocalToExclusive => To.ToMiladi().AddDays(1);
    /// <summary>For the <c>…Utc</c> columns.</summary>
    public DateTime UtcFrom => LocalFrom - Tehran;
    public DateTime UtcToExclusive => LocalToExclusive - Tehran;

    public int Days => (LocalToExclusive - LocalFrom).Days;
    public bool WholeMonths => From.EndsWith("/01", StringComparison.Ordinal) && To == StaffPayText.LastDay(To[..7]);
    public int Months => Index(To) - Index(From) + 1;

    /// <summary>The part that has already come; null when the whole period is ahead.</summary>
    public ReportPeriod UpTo(string today)
        => string.CompareOrdinal(From, today) > 0 ? null : string.CompareOrdinal(To, today) > 0 ? this with { To = today } : this;

    /// <summary>
    /// The period to compare with. A month, season or year is compared with the one before it (or the same one of last year);
    /// while it is still running, only with the same number of days of it, so an unfinished month never looks like a bad one.
    /// </summary>
    public ReportPeriod Comparison(ReportCompare compare, string today)
    {
        if (compare == ReportCompare.None)
            return null;
        var running = WholeMonths && string.CompareOrdinal(From, today) <= 0 && string.CompareOrdinal(today, To) < 0;
        if (compare == ReportCompare.Previous && !WholeMonths)
        {
            var end = LocalFrom.AddDays(-1);
            return new ReportPeriod(end.AddDays(1 - Days).ToShamsi(), end.ToShamsi());
        }
        var months = compare == ReportCompare.LastYear ? 12 : Months;
        return new ReportPeriod(Shift(From, -months, false), Shift(running ? today : To, -months, !running && WholeMonths));
    }

    /// <summary>"1405/08" … the month of <paramref name="day"/>, oldest first.</summary>
    public static List<string> MonthsUntil(string day, int count)
        => [.. Enumerable.Range(0, count).Select(x => Shift(day, x - count + 1, false)[..7])];

    private static int Index(string day) => int.Parse(day[..4]) * 12 + int.Parse(day[5..7]) - 1;

    private static string Shift(string day, int months, bool lastDay)
    {
        var index = Index(day) + months;
        var month = $"{index / 12:0000}/{index % 12 + 1:00}";
        var last = Calendar.GetDaysInMonth(index / 12, index % 12 + 1);
        return $"{month}/{(lastDay ? last : Math.Min(last, int.Parse(day[8..]))):00}";
    }
}

/// <param name="LocationId">Only what belongs to an appointment or project of this location; null = everything.</param>
public sealed record ReportScope(ReportPeriod Period, long? LocationId);

using System.Globalization;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Reports;

/// <summary>
/// Literals and period maths shared by the report queries. The Persian filter values below are <b>exactly</b> the option
/// texts of <c>ManagementReports.aspx</c> (<c>studio-reports-v1.js</c>), including the zero-width non-joiner (U+200C);
/// a unit test compares them with the frontend file, so change both together.
/// </summary>
public static class ReportRules
{
    public const int MaxPageSize = 500;   // 500 = one export page
    public const int MinYear = 1300;
    public const int MaxYear = 1500;
    public const int TopBreakdownItems = 6;
    public const string OtherLabel = "سایر";

    // invoices
    public const string PaidOff = "تسویه";
    public const string Debtor = "بدهکار";
    // appointments
    public const string Registered = "ثبت‌شده";
    public const string Canceled = "کنسل‌شده";
    // production
    public const string TypePhoto = "عکس";
    public const string TypeVideo = "فیلم";
    public const string TypeAlbum = "آلبوم";
    public const string StageWaiting = "در انتظار";
    public const string StageOngoing = "در حال انجام";
    public const string StageReady = "آماده نمایش";
    public const string StageDelivered = "تحویل شده";
    // cheques
    public const string ChequePending = "در انتظار وصول";
    public const string ChequeCleared = "پاس شده";
    public const string ChequeOverdue = "سررسید گذشته";
    public const string ChequeBounced = "برگشت خورده";
    public const string ChequeReturned = "عودت داده شده";
    // tracking
    public const string TrackOpen = "باز";
    public const string TrackClosed = "بسته شده";
    public const string TrackSuccess = "موفق";
    public const string TrackFailed = "ناموفق";

    public static readonly string[] PaymentStatuses = [PaidOff, Debtor];
    public static readonly string[] AppointmentStatuses = [Registered, Canceled];
    public static readonly string[] ProductionTypes = [TypePhoto, TypeVideo, TypeAlbum];
    public static readonly string[] ProductionStages = [StageWaiting, StageOngoing, StageReady, StageDelivered];
    public static readonly string[] ChequeStatuses = [ChequePending, ChequeCleared, ChequeOverdue, ChequeBounced, ChequeReturned];
    public static readonly string[] TrackStatuses = [TrackOpen, TrackClosed];
    public static readonly string[] TrackResults = [TrackSuccess, TrackFailed];

    /// <summary>Reports only an Admin may open (financial / staff-sensitive data). Mirrors <c>restricted</c> in the page.</summary>
    public static bool IsRestricted(string reportKey) => reportKey is "expenses" or "cheques";

    public static readonly string[] MonthNames =
        ["فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"];

    /// <summary>Clamps the requested 0-based page.</summary>
    public static (int PageIndex, int PageSize) NormalizePaging(int pageIndex, int pageSize)
        => (Math.Max(0, pageIndex), Math.Clamp(pageSize, 1, MaxPageSize));

    /// <summary>Jalali "today" (yyyy/MM/dd), the same calendar the date columns use.</summary>
    public static string TodayJalali() => DateTime.Now.ToShamsi();
}

/// <summary>
/// The Jalali period a report covers, as the three forms the data needs: Jalali date strings (tables that only store
/// <c>yyyy/MM/dd</c> text compare lexicographically), and a half-open Gregorian range (tables that store a real
/// <see cref="DateTime"/>). Built on the same <see cref="PersianCalendar"/> as <c>ToShamsi()</c>/<c>ToMiladi()</c>.
/// </summary>
public sealed class ReportPeriod
{
    private static readonly PersianCalendar Calendar = new();

    private ReportPeriod() { }

    public int Year { get; private init; }
    public int? Month { get; private init; }
    /// <summary>True when a single month is reported: the trend is then one point per day instead of per month.</summary>
    public bool Daily => Month.HasValue;
    public string FromJalali { get; private init; }
    public string ToJalali { get; private init; }
    public DateTime FromGregorian { get; private init; }
    /// <summary>Exclusive upper bound (midnight after the last day).</summary>
    public DateTime ToGregorianExclusive { get; private init; }
    public int DaysInPeriodMonth { get; private init; }

    public static ReportPeriod Create(int year, int? month)
    {
        var firstMonth = month ?? 1;
        var lastMonth = month ?? 12;
        var lastDay = Calendar.GetDaysInMonth(year, lastMonth);
        var from = $"{year}/{firstMonth:00}/01";
        var to = $"{year}/{lastMonth:00}/{lastDay:00}";
        return new ReportPeriod
        {
            Year = year,
            Month = month,
            FromJalali = from,
            ToJalali = to,
            FromGregorian = from.ToMiladi(),
            ToGregorianExclusive = to.ToMiladi().AddDays(1),
            DaysInPeriodMonth = month.HasValue ? lastDay : 0
        };
    }

    /// <summary>Jalali (year, month, day) of a Gregorian date, with the .NET calendar the rest of the app uses.</summary>
    public static (int Year, int Month, int Day) JalaliParts(DateTime date)
        => (Calendar.GetYear(date), Calendar.GetMonth(date), Calendar.GetDayOfMonth(date));

    private ReportTrendDto EmptyTrend(string label)
    {
        var trend = new ReportTrendDto { Label = label };
        if (Daily)
        {
            for (var day = 1; day <= DaysInPeriodMonth; day++)
            {
                trend.Labels.Add(day.ToString(CultureInfo.InvariantCulture));
                trend.Values.Add(0);
            }
        }
        else
        {
            trend.Labels.AddRange(ReportRules.MonthNames);
            trend.Values.AddRange(Enumerable.Repeat(0m, 12));
        }
        return trend;
    }

    /// <summary>
    /// Folds grouped sums keyed by Jalali month ("01"–"12") — or by day ("01"–"31") for a single-month period — into the
    /// full series (a point for every month/day, zero when quiet).
    /// </summary>
    public ReportTrendDto BuildTrend(IEnumerable<(string Key, decimal Value)> points, string label)
    {
        var trend = EmptyTrend(label);
        foreach (var (key, value) in points)
        {
            if (!int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var index) || index < 1 || index > trend.Values.Count)
                continue;
            trend.Values[index - 1] += value;
        }
        return trend;
    }

    /// <summary>Same, for rows that only have a Gregorian date (converted day by day to Jalali; days outside the period are ignored).</summary>
    public ReportTrendDto BuildTrendFromDays(IEnumerable<(DateTime Day, decimal Value)> points, string label)
    {
        var (jy, _, _) = JalaliParts(FromGregorian);
        return BuildTrend(points.Select(p =>
        {
            var (y, m, d) = JalaliParts(p.Day);
            var key = y != jy ? "0" : (Daily ? d : m).ToString("00", CultureInfo.InvariantCulture);
            return (key, p.Value);
        }), label);
    }

    /// <summary>Top categories by value, the rest folded into "سایر"; empty categories become "سایر" too.</summary>
    public static List<ReportBreakdownDto> BuildBreakdown(IEnumerable<(string Label, decimal Value)> groups)
    {
        var merged = groups
            .GroupBy(g => string.IsNullOrWhiteSpace(g.Label) ? ReportRules.OtherLabel : g.Label)
            .Select(g => new ReportBreakdownDto { Label = g.Key, Value = g.Sum(x => x.Value) })
            .Where(x => x.Value != 0)
            .OrderByDescending(x => x.Value).ThenBy(x => x.Label)
            .ToList();
        if (merged.Count <= ReportRules.TopBreakdownItems)
            return merged;

        var top = merged.Take(ReportRules.TopBreakdownItems - 1).ToList();
        var rest = merged.Skip(ReportRules.TopBreakdownItems - 1).Sum(x => x.Value);
        var other = top.FirstOrDefault(x => x.Label == ReportRules.OtherLabel);
        if (other != null) other.Value += rest;
        else top.Add(new ReportBreakdownDto { Label = ReportRules.OtherLabel, Value = rest });
        return top;
    }
}

using System.Globalization;
using System.Text.RegularExpressions;
using Studio.Application.Features.CustomerBalances;

namespace Studio.Application.Features.CustomerProfile;

/// <summary>Pure rules of the profile (no EF, no clock): sections, Jalali occasions, list filtering/paging, redaction.</summary>
public static partial class CustomerProfileRules
{
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 100;
    public const string NotFoundMessage = "پرونده مشتری در دسترس نیست";

    public static readonly string[] Sections =
    [
        "overview", "family", "occasions", "insights", "appointments", "projects", "production", "finance", "followups",
        "sms", "loyalty", "surveys", "alerts", "documents", "timeline"
    ];

    public static List<string> AllowedSections(bool loyalty, bool surveys, bool alerts)
        => Sections.Where(s => (s != "loyalty" || loyalty) && (s != "surveys" || surveys) && (s != "alerts" || alerts)).ToList();

    // ── Dates ──────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A real Jalali day written <c>yyyy/MM/dd</c> (Persian digits accepted); anything else is null.</summary>
    public static (int Year, int Month, int Day)? ParseJalali(string value)
    {
        var text = CustomerBalanceRules.NormalizeText(value);
        var parts = text?.Split('/');
        if (parts is not { Length: 3 } || parts[0].Length != 4
            || !int.TryParse(parts[0], out var y) || !int.TryParse(parts[1], out var m) || !int.TryParse(parts[2], out var d))
            return null;
        try
        {
            new PersianCalendar().ToDateTime(y, m, d, 0, 0, 0, 0);
            return (y, m, d);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    public static string Jalali(int year, int month, int day) => $"{year:0000}/{month:00}/{day:00}";

    /// <summary>
    /// The next yearly occurrence of a recorded Jalali date on or after <paramref name="today"/> (studio local day).
    /// 30 Esfand falls on 29 Esfand in a common year (product decision). Null for a missing, malformed or future date.
    /// </summary>
    public static ProfileOccasion Occasion(string title, string personLabel, string originalDate, DateTime today)
    {
        if (ParseJalali(originalDate) is not { } original)
            return null;
        var pc = new PersianCalendar();
        today = today.Date;
        if (pc.ToDateTime(original.Year, original.Month, original.Day, 0, 0, 0, 0) > today)
            return null;

        var year = pc.GetYear(today);
        DateTime In(int y) => pc.ToDateTime(y, original.Month, Math.Min(original.Day, pc.GetDaysInMonth(y, original.Month)), 0, 0, 0, 0);
        var next = In(year);
        if (next < today)
            next = In(++year);

        return new ProfileOccasion
        {
            Title = title,
            PersonLabel = personLabel,
            OriginalDate = Jalali(original.Year, original.Month, original.Day),
            NextDate = Jalali(pc.GetYear(next), pc.GetMonth(next), pc.GetDayOfMonth(next)),
            DaysUntil = (next - today).Days
        };
    }

    // ── Lists ──────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Filters and pages the rows of one family's section. Null error = success.</summary>
    public static (ProfileList List, string Error) Page(long familyId, string section, IReadOnlyList<ProfileRow> rows,
        IReadOnlyDictionary<string, string> typeLabels, List<ProfileField> summary,
        int pageIndex, int pageSize, string q, string type, string from, string to)
    {
        if (pageIndex < 1 || pageSize < 1 || pageSize > MaxPageSize)
            return (null, "صفحه‌بندی نامعتبر است");
        if (q?.Length > MaxSearchLength)
            return (null, "متن جستجو بیش از حد طولانی است");

        string Bound(string value, out bool ok)
        {
            ok = true;
            if (CustomerBalanceRules.NormalizeText(value) == null)
                return null;
            if (ParseJalali(value) is { } d)
                return Jalali(d.Year, d.Month, d.Day);
            ok = false;
            return null;
        }

        var fromKey = Bound(from, out var fromOk);
        var toKey = Bound(to, out var toOk);
        if (!fromOk || !toOk || fromKey != null && toKey != null && string.CompareOrdinal(fromKey, toKey) > 0)
            return (null, "بازه‌ی تاریخ معتبر نیست");

        var text = CustomerBalanceRules.NormalizeText(q);
        bool Matches(string value) => CustomerBalanceRules.NormalizeText(value)?.Contains(text, StringComparison.OrdinalIgnoreCase) == true;

        var filtered = rows.Where(r =>
            (string.IsNullOrEmpty(type) || r.FilterType == type)
            && (fromKey == null || r.DateKey != null && string.CompareOrdinal(r.DateKey, fromKey) >= 0)
            && (toKey == null || r.DateKey != null && string.CompareOrdinal(r.DateKey, toKey) <= 0)
            && (text == null || Matches(r.Title) || Matches(r.Type) || Matches(r.Status) || Matches(r.Staff) || Matches(r.Location)
                || Matches(r.Project) || r.Details?.Any(d => Matches(d.Value)) == true)).ToList();

        var options = rows.Where(r => !string.IsNullOrEmpty(r.FilterType))
            .Select(r => r.FilterType).Distinct()
            .Select(k => new ProfileOption(k, typeLabels != null && typeLabels.TryGetValue(k, out var label) ? label : k))
            .ToList();

        var page = filtered.Skip((int)Math.Min((long)(pageIndex - 1) * pageSize, filtered.Count)).Take(pageSize).ToList();
        return (new ProfileList(familyId, section, page, filtered.Count, options, summary ?? []), null);
    }

    // ── Redaction ──────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Removes links from a sent message: they can carry invitation, payment or invoice tokens.</summary>
    public static string HideLinks(string text) => string.IsNullOrEmpty(text) ? text : Links().Replace(text, "[پیوند]");

    [GeneratedRegex(@"(?:https?://|www\.)\S+|[\w-]+(?:\.[\w-]+)*\.[A-Za-z]{2,}/\S*", RegexOptions.CultureInvariant)]
    private static partial Regex Links();
}

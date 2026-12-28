using System.Globalization;
using Studio.Application.Features.CustomerProfile;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Families.Occasions;

/// <summary>
/// Pure date rules of the occasion greetings (no EF, no clock). Every date is a Jalali one; a day that a month does not
/// have falls on the last day of that month (31 → 30, 30 Esfand → 29).
/// </summary>
public static class OccasionRules
{
    /// <summary>The most days a greeting may be sent before its occasion.</summary>
    public const int MaxLeadDays = 10;

    /// <summary>The value a studio starts with (product decision, 2026-12-28).</summary>
    public const int DefaultLeadDays = 5;

    /// <summary>Messages whose sending day the studio can move before the occasion.</summary>
    public static bool AllowsLeadDays(string templateKey)
        => templateKey == NotificationTemplateKeys.WeddingAnniversary || NotificationTemplateKeys.Mahgard.All.Contains(templateKey);

    public static bool IsValidLeadDays(int days) => days is >= 0 and <= MaxLeadDays;

    /// <summary>1 to 11 for a month-anniversary template, otherwise null.</summary>
    public static int? MonthOf(string templateKey)
    {
        var index = Array.IndexOf(NotificationTemplateKeys.Mahgard.All, templateKey);
        return index is >= 0 and < 11 ? index + 1 : null;
    }

    /// <summary>
    /// The Jalali year of the anniversary that falls between today and <paramref name="leadDays"/> days later, or null.
    /// The recorded day itself is not an anniversary.
    /// </summary>
    public static int? AnniversaryYear(string originalDate, DateTime today, int leadDays)
    {
        var next = CustomerProfileRules.Occasion("", "", originalDate, today);
        if (next == null || next.DaysUntil > leadDays)
            return null;
        var year = int.Parse(next.NextDate[..4], CultureInfo.InvariantCulture);
        return year > CustomerProfileRules.ParseJalali(originalDate)!.Value.Year ? year : null;
    }

    /// <summary>True when the birth date plus <paramref name="months"/> months falls between today and <paramref name="leadDays"/> days later.</summary>
    public static bool IsMonthAnniversaryDue(string birthDate, int months, DateTime today, int leadDays)
    {
        if (CustomerProfileRules.ParseJalali(birthDate) is not { } birth)
            return false;
        var pc = new PersianCalendar();
        var index = birth.Year * 12 + birth.Month - 1 + months;
        var (year, month) = (index / 12, index % 12 + 1);
        var day = pc.ToDateTime(year, month, Math.Min(birth.Day, pc.GetDaysInMonth(year, month)), 0, 0, 0, 0);
        return day >= today.Date && day <= today.Date.AddDays(leadDays);
    }

    /// <summary>Two-digit Jalali months ("01".."12") touched by the window, to narrow the rows read from the database.</summary>
    public static string[] MonthsInWindow(DateTime today, int leadDays)
    {
        var pc = new PersianCalendar();
        return new[] { today, today.AddDays(leadDays) }
            .Select(x => pc.GetMonth(x).ToString("00", CultureInfo.InvariantCulture)).Distinct().ToArray();
    }
}

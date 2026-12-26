using System.Globalization;
using System.Text.RegularExpressions;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Tenants;

/// <summary>Birth date of a studio's owner: Jalali <c>yyyy/MM/dd</c> on the API, a calendar date in the database.</summary>
public static partial class TenantBirthDate
{
    public const string InvalidMessage = "تاریخ تولد معتبر نیست؛ آن را مانند ۱۳۶۵/۰۴/۲۱ وارد کنید.";
    private const int FirstYear = 1300;

    /// <summary>Empty is valid (no birth date); otherwise it must be a real day that is not in the future.</summary>
    public static bool IsValid(string value) => string.IsNullOrWhiteSpace(value) || Parse(value) is not null;

    /// <summary>The date, or <c>null</c> when it is empty or not valid.</summary>
    public static DateOnly? Parse(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var match = Pattern().Match(value.Trim().ToEnglishNumber());
        if (!match.Success)
            return null;

        int Part(int group) => int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
        var (year, month, day) = (Part(1), Part(2), Part(3));
        var calendar = new PersianCalendar();
        if (year < FirstYear || month is < 1 or > 12 || day < 1 || day > calendar.GetDaysInMonth(year, month))
            return null;

        var date = DateOnly.FromDateTime(calendar.ToDateTime(year, month, day, 0, 0, 0, 0));
        return date <= DateOnly.FromDateTime(DateTime.UtcNow) ? date : null;
    }

    public static string Format(DateOnly? date) => date?.ToDateTime(TimeOnly.MinValue).ToShamsi();

    [GeneratedRegex("^([0-9]{4})/([0-9]{1,2})/([0-9]{1,2})$")]
    private static partial Regex Pattern();
}

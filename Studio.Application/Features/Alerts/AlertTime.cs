using System.Globalization;

namespace Studio.Application.Features.Alerts;

/// <summary>
/// Explicit time-base conversions. The database holds three different bases and they must never be compared raw:
/// <list type="bullet">
/// <item><b>Server-local</b> (<c>CreationTime</c>, stamped with <c>DateTime.Now</c>) → <see cref="FromServerLocal"/>.</item>
/// <item><b>Studio wall-clock</b> (<c>Schedule.MiladiDate + Time</c>, tracking next date/time) in Tehran → <see cref="FromTehranWall"/>.</item>
/// <item><b>UTC</b> (alert tables, <c>ProductionTransition</c>) → used as is.</item>
/// </list>
/// Iran has had no DST since 2022 (+03:30); the zone data decides, never a literal offset.
/// </summary>
public static class AlertTime
{
    public static readonly TimeZoneInfo Tehran = FindTehran();

    private static TimeZoneInfo FindTehran()
    {
        foreach (var id in new[] { "Asia/Tehran", "Iran Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }
        return TimeZoneInfo.CreateCustomTimeZone("Asia/Tehran", TimeSpan.FromHours(3.5), "Tehran", "Tehran");
    }

    /// <summary>A value stamped with <c>DateTime.Now</c> on the server.</summary>
    public static DateTime FromServerLocal(DateTime value)
        => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime();

    /// <summary>A studio wall-clock value (no zone stored) in Tehran.</summary>
    public static DateTime FromTehranWall(DateTime wall)
        => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(wall, DateTimeKind.Unspecified), Tehran);

    public static DateTime ToTehran(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Tehran);

    /// <summary>
    /// Date + <c>HH:mm</c> text → UTC instant. When the time is missing or unreadable the instant is the END of that day, so
    /// "overdue/inactive" never fires earlier than the day really ended (no false alarm from an imprecise record).
    /// </summary>
    public static DateTime FromTehranWall(DateTime date, string time)
    {
        var day = date.Date;
        var parsed = TimeSpan.TryParseExact(time?.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var t);
        return FromTehranWall(parsed ? day + t : day.AddDays(1).AddSeconds(-1));
    }

    public static DateTime FromTehranWall(DateTime date, TimeSpan? time)
        => time is { } t ? FromTehranWall(date.Date + t) : FromTehranWall(date.Date.AddDays(1).AddSeconds(-1));
}

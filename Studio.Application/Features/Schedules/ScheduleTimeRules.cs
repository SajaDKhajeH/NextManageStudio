using System.Globalization;

namespace Studio.Application.Features.Schedules;

/// <summary>
/// Shape rules for a booking's time (APP-203). A zero/negative duration makes the requested range empty, so the
/// overlap check misses a booking at exactly the same start; a lenient <c>TimeSpan.TryParse</c> turned "10" into
/// 10 days or silently dropped the time; a range crossing midnight wraps the computed <c>EndTime</c>.
/// </summary>
public static class ScheduleTimeRules
{
    public const int MaxDurationMinutes = 24 * 60;
    /// <summary>Largest choice of the minimum photo count select in the appointment modal.</summary>
    public const int MaxMinimumPhotoCount = 50;
    private static readonly string[] Formats = [@"h\:mm", @"hh\:mm", @"h\:mm\:ss", @"hh\:mm\:ss"];

    /// <summary>Parses "HH:mm" (or "HH:mm:ss"; Persian/Arabic digits accepted) as a time of day.</summary>
    public static bool TryParseTime(string text, out TimeSpan time)
    {
        time = default;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        var latin = new string(text.Trim().Select(ToLatinDigit).ToArray());
        return TimeSpan.TryParseExact(latin, Formats, CultureInfo.InvariantCulture, out time)
            && IsTimeOfDay(time);
    }

    public static bool IsTimeOfDay(TimeSpan time) => time >= TimeSpan.Zero && time < TimeSpan.FromDays(1);

    /// <summary>A timed booking lasts more than zero minutes and ends by midnight.</summary>
    public static bool FitsInDay(TimeSpan start, int durationMinutes)
        => durationMinutes > 0 && durationMinutes <= MaxDurationMinutes
           && IsTimeOfDay(start) && start.Add(TimeSpan.FromMinutes(durationMinutes)) <= TimeSpan.FromDays(1);

    private static char ToLatinDigit(char c) => c switch
    {
        >= '\u06F0' and <= '\u06F9' => (char)('0' + (c - '\u06F0')), // Persian
        >= '\u0660' and <= '\u0669' => (char)('0' + (c - '\u0660')), // Arabic-Indic
        _ => c
    };
}

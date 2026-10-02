using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Tracks.Commands;

public static class TrackDetailValidationRules
{
    public static bool IsValidShamsiDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var date = new PersianDate(value);
        return date.HasDate && date.IsValidDate;
    }

    public static bool IsValidTime(string value)
        => !string.IsNullOrWhiteSpace(value) && System.Text.RegularExpressions.Regex.IsMatch(value, @"^([01]?\d|2[0-3]):[0-5]\d$");

    public static bool IsOptionalParsableLong(string value)
        => string.IsNullOrWhiteSpace(value) || (long.TryParse(value, out var parsed) && parsed > 0);
}

using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules;

/// <summary>
/// Name of the application lock that serializes schedule booking for one tenant and day (CRIT-06).
/// Overlap rules are time-range based (hall overlap, family overlap across halls), which no unique index can express,
/// so every "check availability → insert/move schedule" sequence for a day runs under this lock inside a transaction.
/// </summary>
internal static class ScheduleBookingLock
{
    /// <summary>
    /// The day is written in its one canonical form (<c>1405/09/03</c>) so staff typing <c>1405/9/3</c> and the website
    /// holding the same day take the same lock.
    /// </summary>
    public static string For(int tenantId, string date) => $"schedule-booking:{tenantId}:{Canonical(date)}";

    private static string Canonical(string date)
    {
        var persian = new Studio.Domain.ValueObjects.PersianDate(date);
        return persian.IsValidDate ? persian.MiladiDate.Value.ToShamsi() : date;
    }
}

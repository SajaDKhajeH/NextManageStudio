namespace Studio.Application.Features.Schedules;

/// <summary>
/// Name of the application lock that serializes schedule booking for one tenant and day (CRIT-06).
/// Overlap rules are time-range based (hall overlap, family overlap across halls), which no unique index can express,
/// so every "check availability → insert/move schedule" sequence for a day runs under this lock inside a transaction.
/// </summary>
internal static class ScheduleBookingLock
{
    public static string For(int tenantId, string date) => $"schedule-booking:{tenantId}:{date}";
}

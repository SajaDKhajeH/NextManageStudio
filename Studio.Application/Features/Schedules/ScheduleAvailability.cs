using Studio.Domain.Entities;

namespace Studio.Application.Features.Schedules;

/// <summary>
/// Single definition of "conflicting booking" (MIN-04), shared by staff booking, rescheduling and online booking.
/// Run these checks under <see cref="ScheduleBookingLock"/> inside a transaction (CRIT-06).
/// </summary>
internal static class ScheduleAvailability
{
    /// <summary>
    /// Non-cancelled schedules on <paramref name="date"/> whose time range intersects [start, end),
    /// optionally ignoring the schedule being moved.
    /// </summary>
    public static IQueryable<Schedule> Overlapping(
        this IQueryable<Schedule> schedules, string date, TimeSpan start, TimeSpan end, long? excludeScheduleId = null)
    {
        var query = schedules
            .Where(x => !x.IsCanceled)
            .Where(x => x.Date == date)
            .Where(x => x.Time < end && x.EndTime > start);

        return excludeScheduleId.HasValue
            ? query.Where(x => x.Id != excludeScheduleId.Value)
            : query;
    }

    /// <summary>Is the slot already taken (in <paramref name="hallId"/>, or anywhere when no hall is given)?</summary>
    public static Task<bool> IsSlotTakenAsync(
        this IQueryable<Schedule> schedules, string date, TimeSpan start, TimeSpan end, long? hallId,
        CancellationToken ct, long? excludeScheduleId = null)
    {
        var query = schedules.Overlapping(date, start, end, excludeScheduleId);
        if (hallId.HasValue)
            query = query.Where(x => x.HallId == hallId);
        return query.AnyAsync(ct);
    }

    /// <summary>Does the family already have another booking overlapping this slot?</summary>
    public static Task<bool> FamilyHasOverlapAsync(
        this IQueryable<Schedule> schedules, string date, TimeSpan start, TimeSpan end, long familyId,
        CancellationToken ct, long? excludeScheduleId = null)
        => schedules.Overlapping(date, start, end, excludeScheduleId)
            .Where(x => x.FamilyId == familyId)
            .AnyAsync(ct);
}

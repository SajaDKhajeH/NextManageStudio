using Studio.Domain.Entities;
using Studio.Shared.Constants;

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

    /// <summary>
    /// Is the time kept by a live hold of the booking website (a customer choosing it right now)? Staff booking, rescheduling and
    /// the website all treat it as taken; a hold past its expiry takes nothing. Run under the same <see cref="ScheduleBookingLock"/>.
    /// </summary>
    public static Task<bool> IsSlotHeldAsync(
        this IStudioUnitOfWork uow, string date, TimeSpan start, TimeSpan end, long? hallId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        // By real date, not by text: staff may type 1405/9/3 where the hold stored 1405/09/03.
        var day = new Studio.Domain.ValueObjects.PersianDate(date);
        if (!day.IsValidDate)
            return Task.FromResult(false);
        var miladi = day.MiladiDate.Value.Date;
        var query = uow.BookingRequests.AsNoTracking()
            .Where(x => x.Status == BookingRequestStatus.Held && x.ExpiresUtc > now)
            .Where(x => x.MiladiDate == miladi && x.Time < end && x.EndTime > start);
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

    /// <summary>
    /// Working-time rule for a booking (APP-201, one definition for create and reschedule): on a configured work day of
    /// the hall the slot must fit one shift (and its slot duration); without shifts the tenant's work hours and slot
    /// interval apply. An off day is refused.
    /// </summary>
    public static async Task<Result> ValidateWorkingTimeAsync(
        IStudioUnitOfWork uow, int tenantId, long? hallId, DateOnly? miladiDate,
        TimeSpan start, TimeSpan end, int durationMinutes, CancellationToken ct)
    {
        if (hallId.HasValue && miladiDate.HasValue)
        {
            var day = miladiDate.Value;
            var workDay = await uow.StudioWorkDays
                .AsNoTracking()
                .Include(x => x.Shifts)
                .FirstOrDefaultAsync(x => x.HallId == hallId.Value && x.MiladiDate == day, ct);

            if (workDay != null)
            {
                if (workDay.IsOff)
                    return Result.Invalid("سالن در این تاریخ تعطیل می‌باشد");

                if (workDay.Shifts != null && workDay.Shifts.Any())
                {
                    var matchedShift = workDay.Shifts.FirstOrDefault(s => start >= s.StartTime && end <= s.EndTime);
                    if (matchedShift == null)
                        return Result.Invalid("ساعت انتخابی خارج از بازه شیفت‌های کاری تعریف‌شده برای این سالن است");
                    if (matchedShift.SlotDuration > 0 && durationMinutes % matchedShift.SlotDuration != 0)
                        return Result.Invalid($"مدت زمان انتخابی باید مضربی از {matchedShift.SlotDuration} دقیقه باشد");
                    return Result.Ok();
                }
            }
        }

        var settings = await uow.Settings
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId &&
                (x.Key == SettingKeys.WorkStartTime ||
                 x.Key == SettingKeys.WorkEndTime ||
                 x.Key == SettingKeys.SlotIntervalMinutes))
            .ToDictionaryAsync(x => x.Key, x => x.Value, ct);

        settings.TryGetValue(SettingKeys.WorkStartTime, out var workStartText);
        settings.TryGetValue(SettingKeys.WorkEndTime, out var workEndText);
        settings.TryGetValue(SettingKeys.SlotIntervalMinutes, out var intervalText);

        if (TimeSpan.TryParse(workStartText, out var workStart) && TimeSpan.TryParse(workEndText, out var workEnd)
            && (start < workStart || end > workEnd))
            return Result.Invalid("ساعت انتخابی خارج از بازه کاری است");

        if (int.TryParse(intervalText, out var slotMinutes) && slotMinutes > 0 && durationMinutes % slotMinutes != 0)
            return Result.Invalid($"مدت زمان نوبت باید مضربی از {slotMinutes} دقیقه باشد");

        return Result.Ok();
    }
}

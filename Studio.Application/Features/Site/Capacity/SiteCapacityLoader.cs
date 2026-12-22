using Studio.Domain.Entities;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Site.Capacity;

/// <summary>
/// Loads what <see cref="SiteCapacity"/> needs for a date range in a fixed number of queries (work days with shifts,
/// holidays, bookings, and holds are added by the caller), whatever the number of days or halls.
/// </summary>
internal static class SiteCapacityLoader
{
    /// <summary>The capacity of the halls for the range, with the studio's minimum lead time (one call, a fixed number of queries).</summary>
    public static async Task<SiteCapacity> BuildAsync(
        IStudioUnitOfWork uow, IReadOnlyCollection<long> hallIds, DateOnly from, DateOnly to, DateTime now, DateTime utcNow, CancellationToken ct, long? exceptRequestId = null)
    {
        var lead = await uow.SiteProfiles.AsNoTracking().Select(x => x.MinLeadMinutes).FirstOrDefaultAsync(ct);
        var (workDays, holidays, busy) = await LoadAsync(uow, hallIds, from, to, utcNow, ct, exceptRequestId);
        return new SiteCapacity(workDays, holidays, busy, now, lead);
    }

    public static async Task<(List<CapacityWorkDay> WorkDays, List<DateOnly> Holidays, List<CapacityBusy> Busy)> LoadAsync(
        IStudioUnitOfWork uow, IReadOnlyCollection<long> hallIds, DateOnly from, DateOnly to, DateTime utcNow, CancellationToken ct, long? exceptRequestId = null)
    {
        var fromTime = from.ToDateTime(TimeOnly.MinValue);
        var toTime = to.ToDateTime(TimeOnly.MinValue);

        var workDayRows = await uow.StudioWorkDays.AsNoTracking()
            .Where(x => hallIds.Contains(x.HallId) && x.MiladiDate >= from && x.MiladiDate <= to)
            .Select(x => new
            {
                x.HallId, x.MiladiDate, x.IsOff,
                Shifts = x.Shifts.Select(s => new { s.StartTime, s.EndTime, s.SlotDuration }).ToList()
            })
            .ToListAsync(ct);

        // Holiday.Date is typed by staff and stored as given (digits, zero padding), so a text range in SQL cannot be trusted.
        // A studio has a few dozen holidays a year: read them all and compare real dates.
        var holidayTexts = await uow.Holidays.AsNoTracking().Select(x => x.Date).ToListAsync(ct);

        // A booking without a time takes none; a booking without a hall takes the time in every hall.
        var busyRows = await uow.Schedules.AsNoTracking()
            .Where(x => !x.IsCanceled && x.Time != null && x.MiladiDate >= fromTime && x.MiladiDate <= toTime)
            .Select(x => new { x.MiladiDate, x.HallId, Start = x.Time.Value, x.Duration })
            .ToListAsync(ct);

        // A live hold takes its time like a booking; one past its expiry takes nothing, cleaned up or not.
        var holdRows = await uow.BookingRequests.AsNoTracking()
            .Where(x => x.Status == BookingRequestStatus.Held && x.ExpiresUtc > utcNow && x.Id != exceptRequestId && x.MiladiDate >= fromTime && x.MiladiDate <= toTime)
            .Select(x => new { x.MiladiDate, x.HallId, x.Time, x.EndTime })
            .ToListAsync(ct);

        return (
            workDayRows.Select(r => new CapacityWorkDay(r.HallId, r.MiladiDate, r.IsOff,
                r.Shifts.Select(s => new CapacityShift(s.StartTime, s.EndTime, s.SlotDuration)).ToList())).ToList(),
            holidayTexts.Select(ParseHoliday).Where(d => d.HasValue && d.Value >= from && d.Value <= to).Select(d => d.Value).ToList(),
            busyRows.Select(r => new CapacityBusy(DateOnly.FromDateTime(r.MiladiDate), r.HallId, r.Start,
                r.Start + TimeSpan.FromMinutes(r.Duration)))
                .Concat(holdRows.Select(h => new CapacityBusy(DateOnly.FromDateTime(h.MiladiDate), h.HallId, h.Time, h.EndTime))).ToList());
    }

    private static DateOnly? ParseHoliday(string persian)
    {
        try { return DateOnly.FromDateTime(persian.ToEnglishNumber().ToMiladi()); }
        catch { return null; } // a malformed old row must not close or break the site
    }
}

namespace Studio.Application.Features.Site.Capacity;

/// <summary>A shift of a hall on one day.</summary>
public sealed record CapacityShift(TimeSpan Start, TimeSpan End, int SlotMinutes);

/// <summary>A work day of a hall as the studio registered it (<see cref="IsOff"/> = closed).</summary>
public sealed record CapacityWorkDay(long HallId, DateOnly Date, bool IsOff, IReadOnlyList<CapacityShift> Shifts);

/// <summary>
/// Time that is taken: a booking, or a customer's hold. <c>HallId == null</c> is a booking made without a hall (the old
/// public API): it takes that time in every hall, so the same time cannot be booked twice.
/// </summary>
public sealed record CapacityBusy(DateOnly Date, long? HallId, TimeSpan Start, TimeSpan End);

/// <summary>One bookable time. Only its state is public: never who took it.</summary>
public sealed record SiteSlot(TimeSpan Start, TimeSpan End, bool Free);

/// <summary>One shift of a day (as registered) with the slots still offered in it.</summary>
public sealed record SiteShiftSlots(TimeSpan Start, TimeSpan End, IReadOnlyList<SiteSlot> Slots);

/// <summary>
/// Builds the slots a customer sees from rows that were loaded once for the whole range (see
/// <see cref="SiteCapacityLoader"/>), so a month or a week costs no more queries than one day. Pure: no database, no clock.
/// Rules: no registered shift (month not filled in), a day switched off or an official holiday means closed; a slot is as
/// long as the hall's slot setting or else the shift's own; it is taken when any booking or hold of the hall (or without a
/// hall) overlaps it; it is not shown at all when it is in the past or sooner than the minimum lead time.
/// </summary>
public sealed class SiteCapacity
{
    private readonly Dictionary<(long Hall, DateOnly Date), CapacityWorkDay> _days;
    private readonly HashSet<DateOnly> _holidays;
    private readonly ILookup<DateOnly, CapacityBusy> _busy;
    private readonly DateTime _earliest;

    /// <param name="now">Local time of the studio (the same clock as the panel).</param>
    /// <param name="minLeadMinutes">A slot starting sooner than this from now is not offered.</param>
    public SiteCapacity(IEnumerable<CapacityWorkDay> workDays, IEnumerable<DateOnly> holidays, IEnumerable<CapacityBusy> busy,
        DateTime now, int minLeadMinutes)
    {
        _days = workDays.GroupBy(x => (x.HallId, x.Date)).ToDictionary(g => g.Key, g => g.First());
        _holidays = holidays.ToHashSet();
        _busy = busy.ToLookup(x => x.Date);
        _earliest = now.AddMinutes(Math.Max(0, minLeadMinutes));
    }

    /// <param name="slotMinutes">The hall's slot length for the type; <c>null</c> = the length of the shift.</param>
    public IReadOnlyList<SiteSlot> Slots(long hallId, DateOnly date, int? slotMinutes) => Slots(hallId, date, slotMinutes, applyLeadTime: true);

    /// <param name="applyLeadTime"><c>false</c> for a customer who already holds the time: it must not vanish from under them.</param>
    public IReadOnlyList<SiteSlot> Slots(long hallId, DateOnly date, int? slotMinutes, bool applyLeadTime)
        => ShiftSlots(hallId, date, slotMinutes, applyLeadTime).SelectMany(s => s.Slots).ToList();

    /// <summary>The same slots grouped by the shift they belong to, in time order; a shift with no slot left is not returned.</summary>
    public IReadOnlyList<SiteShiftSlots> ShiftSlots(long hallId, DateOnly date, int? slotMinutes, bool applyLeadTime = true)
    {
        if (_holidays.Contains(date) || !_days.TryGetValue((hallId, date), out var day) || day.IsOff)
            return [];

        var taken = _busy[date].Where(b => b.HallId == null || b.HallId == hallId).ToList();
        var shifts = new List<SiteShiftSlots>();
        foreach (var shift in day.Shifts.OrderBy(s => s.Start))
        {
            var length = slotMinutes ?? (shift.SlotMinutes > 0 ? shift.SlotMinutes : (int)(shift.End - shift.Start).TotalMinutes);
            if (length <= 0)
                continue;
            var step = TimeSpan.FromMinutes(length);
            var slots = new List<SiteSlot>();
            for (var start = shift.Start; start + step <= shift.End; start += step)
            {
                var end = start + step;
                if (applyLeadTime && date.ToDateTime(TimeOnly.MinValue) + start < _earliest)
                    continue;
                slots.Add(new SiteSlot(start, end, Free: !taken.Any(b => b.Start < end && b.End > start)));
            }
            if (slots.Count > 0)
                shifts.Add(new SiteShiftSlots(shift.Start, shift.End, slots));
        }
        return shifts;
    }

    public int FreeCount(long hallId, DateOnly date, int? slotMinutes)
        => Slots(hallId, date, slotMinutes).Count(s => s.Free);

    /// <summary>Is <paramref name="start"/> one of the slots offered and free? A time that is not a generated slot is refused.</summary>
    public bool IsFreeSlot(long hallId, DateOnly date, int? slotMinutes, TimeSpan start, bool applyLeadTime = true)
        => Slots(hallId, date, slotMinutes, applyLeadTime).Any(s => s.Start == start && s.Free);
}

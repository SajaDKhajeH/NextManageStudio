using Studio.Application.Features.Site.Capacity;

namespace Studio.UnitTests.Site;

public class SiteCapacityTests
{
    private static readonly DateOnly Day = new(2026, 12, 20);
    private static readonly DateTime Morning = new(2026, 12, 20, 6, 0, 0);
    private static TimeSpan T(string t) => TimeSpan.Parse(t);

    private static CapacityWorkDay Work(long hall = 1, bool off = false, DateOnly? date = null, params CapacityShift[] shifts)
        => new(hall, date ?? Day, off, shifts.Length == 0 ? [new CapacityShift(T("09:00"), T("12:00"), 60)] : shifts);

    private static SiteCapacity Build(IEnumerable<CapacityWorkDay> days, IEnumerable<CapacityBusy> busy = null,
        IEnumerable<DateOnly> holidays = null, DateTime? now = null, int lead = 0)
        => new(days, holidays ?? [], busy ?? [], now ?? Morning, lead);

    [Fact]
    public void Slots_are_cut_from_the_shift_by_its_slot_length()
    {
        var slots = Build([Work()]).Slots(1, Day, null);
        Assert.Equal(["09:00", "10:00", "11:00"], slots.Select(s => s.Start.ToString(@"hh\:mm")));
        Assert.All(slots, s => Assert.True(s.Free));
    }

    [Fact]
    public void The_hall_slot_length_wins_and_a_partial_slot_at_the_end_is_dropped()
    {
        var slots = Build([Work()]).Slots(1, Day, 50);
        Assert.Equal(["09:00", "09:50", "10:40"], slots.Select(s => s.Start.ToString(@"hh\:mm"))); // 11:30 + 50 > 12:00
    }

    [Fact]
    public void A_shift_without_a_slot_length_is_one_slot()
    {
        var slots = Build([Work(shifts: new CapacityShift(T("09:00"), T("12:00"), 0))]).Slots(1, Day, null);
        Assert.Single(slots);
    }

    [Fact]
    public void A_day_without_work_day_a_switched_off_day_and_a_holiday_are_closed()
    {
        Assert.Empty(Build([]).Slots(1, Day, null));                                    // month not filled in
        Assert.Empty(Build([Work(off: true)]).Slots(1, Day, null));
        Assert.Empty(Build([Work()], holidays: [Day]).Slots(1, Day, null));
        Assert.Empty(Build([Work(hall: 2)]).Slots(1, Day, null));                       // another hall's day
        Assert.Empty(Build([Work()]).Slots(1, Day.AddDays(1), null));
    }

    [Fact]
    public void A_booking_of_the_hall_or_without_a_hall_takes_the_overlapping_slots_only()
    {
        var busy = new[]
        {
            new CapacityBusy(Day, 1, T("09:30"), T("10:15")),      // touches 09:00 and 10:00
            new CapacityBusy(Day, 2, T("11:00"), T("12:00")),      // another hall: no effect
        };
        var slots = Build([Work()], busy).Slots(1, Day, null);
        Assert.Equal([false, false, true], slots.Select(s => s.Free));

        var anywhere = Build([Work()], [new CapacityBusy(Day, null, T("11:00"), T("12:00"))]).Slots(1, Day, null);
        Assert.Equal([true, true, false], anywhere.Select(s => s.Free));
    }

    [Fact]
    public void Back_to_back_bookings_do_not_block_the_neighbour()
    {
        var slots = Build([Work()], [new CapacityBusy(Day, 1, T("10:00"), T("11:00"))]).Slots(1, Day, null);
        Assert.Equal([true, false, true], slots.Select(s => s.Free));
    }

    [Fact]
    public void Past_times_and_times_inside_the_lead_time_are_not_shown()
    {
        var now = new DateTime(2026, 12, 20, 9, 30, 0);
        Assert.Equal(["10:00", "11:00"], Build([Work()], now: now).Slots(1, Day, null).Select(s => s.Start.ToString(@"hh\:mm")));
        Assert.Equal(["11:00"], Build([Work()], now: now, lead: 60).Slots(1, Day, null).Select(s => s.Start.ToString(@"hh\:mm")));
        Assert.Empty(Build([Work()], now: now.AddDays(1)).Slots(1, Day, null));
    }

    [Fact]
    public void Only_generated_free_times_can_be_booked()
    {
        var capacity = Build([Work()], [new CapacityBusy(Day, 1, T("10:00"), T("11:00"))]);
        Assert.True(capacity.IsFreeSlot(1, Day, null, T("09:00")));
        Assert.False(capacity.IsFreeSlot(1, Day, null, T("10:00")));   // taken
        Assert.False(capacity.IsFreeSlot(1, Day, null, T("09:30")));   // not a slot
        Assert.Equal(2, capacity.FreeCount(1, Day, null));
    }

    [Fact]
    public void Several_shifts_and_halls_share_one_load()
    {
        var days = new[]
        {
            Work(shifts: [new CapacityShift(T("09:00"), T("10:00"), 30), new CapacityShift(T("16:00"), T("17:00"), 60)]),
            Work(hall: 2),
        };
        var capacity = Build(days);
        Assert.Equal(3, capacity.FreeCount(1, Day, null));
        Assert.Equal(3, capacity.FreeCount(2, Day, null));
    }

    [Fact]
    public void Slots_are_grouped_by_shift_and_a_shift_with_nothing_left_is_dropped()
    {
        var day = Work(shifts: [new CapacityShift(T("16:00"), T("18:00"), 60), new CapacityShift(T("09:00"), T("11:00"), 60)]);
        var shifts = Build([day]).ShiftSlots(1, Day, null);
        Assert.Equal(["09:00", "16:00"], shifts.Select(s => s.Start.ToString(@"hh\:mm")));
        Assert.Equal(["09:00", "10:00"], shifts[0].Slots.Select(s => s.Start.ToString(@"hh\:mm")));
        Assert.Equal(["16:00", "17:00"], shifts[1].Slots.Select(s => s.Start.ToString(@"hh\:mm")));

        var afternoon = Build([day], now: Day.ToDateTime(new TimeOnly(12, 0))).ShiftSlots(1, Day, null);
        Assert.Equal(["16:00"], afternoon.Select(s => s.Start.ToString(@"hh\:mm")));
    }

    [Fact]
    public void Slots_carry_no_identity()
        => Assert.Equal(["Start", "End", "Free"], typeof(SiteSlot).GetProperties().Select(p => p.Name).Where(n => n != "EqualityContract"));

    [Fact]
    public void Public_calendar_and_slot_answers_have_no_identity_fields()
    {
        var names = new[] { typeof(Studio.Application.Features.Site.Public.SiteCalendarDayDto), typeof(Studio.Application.Features.Site.Public.SiteSlotDto),
                typeof(Studio.Application.Features.Site.Public.SiteSlotsDto), typeof(Studio.Application.Features.Site.Public.SiteShiftDto) }
            .SelectMany(t => t.GetProperties().Select(p => p.Name)).Order().ToList();
        Assert.Equal(["Date", "Date", "End", "End", "Free", "Free", "Shifts", "Slots", "Slots", "Start", "Start", "State"], names);
    }
}

using Studio.Application.Features.Schedules;
using Studio.Domain.Entities;

namespace Studio.UnitTests.Schedules;

/// <summary>MIN-04: the single overlap rule used by staff booking, rescheduling and online booking.</summary>
public class ScheduleAvailabilityTests
{
    private const string Day = "1405/08/12";

    private static Schedule Booking(long id, string start, string end, bool canceled = false, string date = Day)
        => new() { Id = id, Date = date, Time = TimeSpan.Parse(start), EndTime = TimeSpan.Parse(end), IsCanceled = canceled };

    private static long[] Conflicts(IEnumerable<Schedule> existing, string start, string end, long? exclude = null)
        => existing.AsQueryable()
            .Overlapping(Day, TimeSpan.Parse(start), TimeSpan.Parse(end), exclude)
            .Select(x => x.Id)
            .ToArray();

    [Theory]
    [InlineData("10:00", "11:00", true)]   // identical
    [InlineData("10:30", "11:30", true)]   // partial overlap
    [InlineData("09:00", "12:00", true)]   // encloses
    [InlineData("11:00", "12:00", false)]  // back-to-back after
    [InlineData("09:00", "10:00", false)]  // back-to-back before
    public void Detects_time_range_intersection(string start, string end, bool conflicts)
        => Assert.Equal(conflicts, Conflicts([Booking(1, "10:00", "11:00")], start, end).Length > 0);

    [Fact]
    public void Ignores_cancelled_and_other_days()
        => Assert.Empty(Conflicts(
            [Booking(1, "10:00", "11:00", canceled: true), Booking(2, "10:00", "11:00", date: "1405/08/13")],
            "10:00", "11:00"));

    [Fact]
    public void A_moved_booking_does_not_conflict_with_itself()
        => Assert.Empty(Conflicts([Booking(7, "10:00", "11:00")], "10:30", "11:30", exclude: 7));
}

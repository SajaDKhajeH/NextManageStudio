using Studio.Infrastructure.BackgroundServices.Alerts;

namespace Studio.UnitTests.Alerts;

public class FullSweepScheduleTests
{
    [Fact]
    public void Frequent_hints_do_not_postpone_the_full_sweep()
    {
        var schedule = new FullSweepSchedule(TimeSpan.FromMinutes(5));
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // A hint wakes the worker every minute for 20 minutes.
        var sweeps = Enumerable.Range(0, 21).Where(m => schedule.TakeIfDue(start.AddMinutes(m))).ToList();

        Assert.Equal([0, 5, 10, 15, 20], sweeps);
        Assert.Equal(TimeSpan.Zero, schedule.Remaining(start.AddHours(1)));
    }
}

using Microsoft.Extensions.Localization;
using Studio.Application;
using Studio.Application.Features.Schedules;
using Studio.Application.Features.Schedules.Commands.CreateSchedule;
using Studio.Domain.Entities;

namespace Studio.UnitTests.Schedules;

/// <summary>APP-203: durations, time formats and boundary overlaps.</summary>
public class ScheduleTimeRulesTests
{
    [Theory]
    [InlineData("10:30", true)]
    [InlineData("9:05", true)]
    [InlineData("10:30:00", true)]
    [InlineData("۱۰:۳۰", true)]   // Persian digits
    [InlineData("10", false)]     // was 10 DAYS
    [InlineData("10.30", false)]
    [InlineData("24:00", false)]
    [InlineData("abc", false)]
    public void Parses_only_times_of_day(string text, bool ok)
        => Assert.Equal(ok, ScheduleTimeRules.TryParseTime(text, out _));

    [Theory]
    [InlineData("10:00", 60, true)]
    [InlineData("23:00", 60, true)]   // ends exactly at midnight
    [InlineData("23:30", 60, false)]  // crosses midnight
    [InlineData("10:00", 0, false)]
    [InlineData("10:00", -30, false)]
    public void Timed_booking_has_positive_duration_within_the_day(string start, int minutes, bool ok)
        => Assert.Equal(ok, ScheduleTimeRules.FitsInDay(TimeSpan.Parse(start), minutes));

    [Fact]
    public void Zero_duration_at_an_existing_start_is_missed_by_overlap_so_it_is_rejected_earlier()
    {
        var existing = new[] { new Schedule { Id = 1, Date = "1405/08/12", Time = TimeSpan.Parse("10:00"), EndTime = TimeSpan.Parse("11:00") } };
        var start = TimeSpan.Parse("10:00");

        // The overlap rule cannot see an empty range at the same start ...
        Assert.Empty(existing.AsQueryable().Overlapping("1405/08/12", start, start));
        // ... therefore a zero duration never reaches it.
        Assert.False(ScheduleTimeRules.FitsInDay(start, 0));
    }

    [Theory]
    [InlineData("10:00", 0, false)]
    [InlineData("10", 60, false)]
    [InlineData("23:30", 60, false)]
    [InlineData("10:00", 60, true)]
    [InlineData(null, 0, true)]   // untimed schedule
    public void Validator_applies_the_rules(string time, int duration, bool valid)
    {
        var validator = new CreateScheduleCommandValidator(new KeyLocalizer());
        var result = validator.Validate(new CreateScheduleCommand
        {
            FamilyId = 1,
            PhotoTopicId = 1,
            Date = "1405/08/12",
            Time = time,
            Duration = duration
        });
        Assert.Equal(valid, result.IsValid);
    }

    private sealed class KeyLocalizer : IStringLocalizer<SharedResource>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}

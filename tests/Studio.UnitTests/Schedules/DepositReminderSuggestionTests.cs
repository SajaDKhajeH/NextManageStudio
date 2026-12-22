using Studio.Application.Features.Schedules.Queries.GetScheduleDepositState;

namespace Studio.UnitTests.Schedules;

public class DepositReminderSuggestionTests
{
    private static readonly DateTime LongBefore = new(2026, 1, 1);
    private static readonly TimeSpan Ten = new(10, 30, 0);

    [Fact]
    public void Counts_back_from_the_appointment()
        => Assert.Equal(("1405/10/09", "10:30"), DepositReminderSuggestion.Before("1405/10/10", Ten, 24, LongBefore));

    [Fact]
    public void The_time_is_zero_padded_for_the_time_input()
        => Assert.Equal(("1405/10/10", "09:05"), DepositReminderSuggestion.Before("1405/10/10", new TimeSpan(21, 5, 0), 12, LongBefore));

    [Fact]
    public void Crosses_a_jalali_month_boundary()
        => Assert.Equal(("1405/06/31", "22:30"), DepositReminderSuggestion.Before("1405/07/01", Ten, 12, LongBefore));

    [Fact]
    public void Nothing_is_suggested_without_an_appointment_time_or_for_a_moment_already_past()
    {
        Assert.Null(DepositReminderSuggestion.Before("1405/10/10", null, 24, LongBefore));
        Assert.Null(DepositReminderSuggestion.Before(null, Ten, 24, LongBefore));
        Assert.Null(DepositReminderSuggestion.Before("1405/10/10", Ten, 24, new DateTime(2030, 1, 1)));
    }
}

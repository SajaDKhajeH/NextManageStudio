using Studio.Application.Features.Notification.Queries.GetNotifications;
using Xunit;

namespace Studio.UnitTests.Notifications;

/// <summary>The sent-SMS page offers delete for the statuses the delete command accepts, and nothing else.</summary>
public class NotificationStatusTests
{
    private static readonly DateTime Now = new(2026, 12, 20, 12, 0, 0);
    private static readonly DateTime Past = Now.AddHours(-1);
    private static readonly DateTime Future = Now.AddHours(1);

    [Theory]
    // sent wins over everything, even an old failure
    [InlineData(true, false, true, false, 3)]
    // a canceled reminder (appointment changed) is shown as canceled, failed or not
    [InlineData(false, true, true, false, 0)]
    [InlineData(false, true, false, false, 0)]
    [InlineData(false, true, false, true, 0)]
    [InlineData(false, false, true, true, -1)]
    [InlineData(false, false, false, false, 1)]
    [InlineData(false, false, false, true, 2)]
    public void StatusOf_follows_the_sent_canceled_failed_order(bool sent, bool canceled, bool failed, bool future, int expected)
    {
        var status = GetNotificationsDto.StatusOf(sent ? Past : null, canceled, failed ? Past : null, future ? Future : Past, Now);

        Assert.Equal(expected, status);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    public void Only_failed_and_overdue_unsent_rows_are_deletable(int status, bool deletable)
        => Assert.Equal(deletable, GetNotificationsDto.IsDeletableStatus(status));

    [Fact]
    public void Canceled_status_has_its_own_text()
        => Assert.Equal("لغو شده", new GetNotificationsDto { Status = 0 }.StatusText);
}

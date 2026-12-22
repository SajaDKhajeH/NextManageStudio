using Studio.Application.Features.Notification.Commands.RetrySendNotification;
using Studio.Application.Features.Notification.Queries.GetNotifications;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities;
using Studio.UnitTests.Schedules;
using static Studio.UnitTests.Schedules.ScheduleNotificationDoubles;

namespace Studio.UnitTests.Security;

/// <summary>SEC-N05: staff must not be able to read, search or re-send an OTP through the SMS log.</summary>
public class OtpLogExposureTests
{
    private const string Mobile = "09121234567";

    [Theory]
    [InlineData("")]
    [InlineData("482913")] // the code itself
    [InlineData(Mobile)]
    public async Task Sms_log_never_returns_otp_rows(string search)
    {
        var uow = ScheduleNotificationTests.Seed();
        var otp = Notification.ForOTP(1, Mobile, "code 482913", 51, 482913);
        var ordinary = Notification.Public(1, Mobile, "hello", 51, null);
        (otp.Id, ordinary.Id) = (1, 2);
        otp.CreationTime = ordinary.CreationTime = DateTime.Now;
        otp.Person = ordinary.Person = new Person { FirstName = "a", LastName = "b" };
        uow.Notifications.Add(otp);
        uow.Notifications.Add(ordinary);

        var result = await new GetNotificationsQueryHandler(uow)
            .Handle(new GetNotificationsQuery { SearchText = search, PageSize = 10 }, default);

        var expected = search == "482913" ? Array.Empty<long>() : new[] { 2L };
        Assert.Equal(expected, result.Items.Select(x => x.Id).ToArray());
        Assert.Equal(expected.Length, result.TotalCount);
    }

    [Fact]
    public async Task Failed_otp_cannot_be_retried()
    {
        var uow = ScheduleNotificationTests.Seed();
        var otp = Notification.ForOTP(1, Mobile, "code 482913", 51, 482913);
        otp.Id = 1;
        otp.SetFailed("provider down");
        uow.Notifications.Add(otp);
        var sender = new Sms();

        var result = await new RetrySendNotificationCommandHandler(sender, uow, new ScheduleNotifications(uow))
            .Handle(new RetrySendNotificationCommand([1]), default);

        Assert.Empty(sender.Sent);
        Assert.Empty(result.Data);
        Assert.Null(otp.SentTime);
    }
}

using Studio.Application.Features.Transactions;
using Studio.Domain.Enums;
using ShortUrlEntity = Studio.Domain.Entities.ShortUrl;

namespace Studio.UnitTests.Security;

/// <summary>APP-300: resolving what a verified online payment is for must never dereference a missing short link.</summary>
public class OnlinePaymentPurposeTests
{
    private static ShortUrlEntity Link(ShortUrlTypes type, long? entityId) => new() { ShortUrlType = type, TypeEntityId = entityId };

    [Fact]
    public void Customer_panel_payment_without_a_short_link_is_a_customer_payment()
    {
        var (payRegard, scheduleId) = OnlinePaymentPurpose.Resolve(null);

        Assert.Equal(PayRegards.CustomerPay, payRegard);
        Assert.Null(scheduleId);
    }

    [Fact]
    public void Schedule_deposit_link_credits_the_schedule()
    {
        var (payRegard, scheduleId) = OnlinePaymentPurpose.Resolve(Link(ShortUrlTypes.ScheduleDeposit, 42));

        Assert.Equal(PayRegards.ScheduleDeposit, payRegard);
        Assert.Equal(42, scheduleId);
    }

    [Theory]
    [InlineData(ShortUrlTypes.Payment)]
    [InlineData(ShortUrlTypes.RulesAcceptance)]
    public void Other_links_are_customer_payments_without_a_schedule(ShortUrlTypes type)
    {
        var (payRegard, scheduleId) = OnlinePaymentPurpose.Resolve(Link(type, 42));

        Assert.Equal(PayRegards.CustomerPay, payRegard);
        Assert.Null(scheduleId);
    }
}

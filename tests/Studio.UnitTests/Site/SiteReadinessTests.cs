using Studio.Application.Features.Site;
using Studio.Domain.Entities;
using Xunit;

namespace Studio.UnitTests.Site;

public class SiteReadinessTests
{
    private static SiteReadiness.Facts Ready(Func<SiteReadiness.Facts, SiteReadiness.Facts> change = null)
    {
        var f = new SiteReadiness.Facts(true, 2, SitePaymentMode.Receipt, 500_000, false, 1, 3, [], true);
        return change?.Invoke(f) ?? f;
    }

    [Fact]
    public void A_complete_studio_can_go_live_with_no_open_items()
    {
        var list = SiteReadiness.Build(Ready());
        Assert.True(SiteReadiness.CanActivate(list));
        Assert.All(list, x => Assert.True(x.Done, x.Key));
    }

    [Theory]
    [InlineData("address")]
    [InlineData("topics")]
    [InlineData("payment")]
    [InlineData("deposit")]
    public void An_essential_gap_blocks_activation(string key)
    {
        var f = key switch
        {
            "address" => Ready(x => x with { HasWebsiteUrl = false }),
            "topics" => Ready(x => x with { OfferedTopics = 0 }),
            "payment" => Ready(x => x with { UsableAccounts = 0 }),
            _ => Ready(x => x with { Deposit = 0 })
        };
        var list = SiteReadiness.Build(f);
        Assert.False(SiteReadiness.CanActivate(list));
        Assert.False(list.Single(x => x.Key == key).Done);
    }

    [Fact]
    public void Gateway_mode_needs_a_ready_gateway()
    {
        Assert.False(SiteReadiness.CanActivate(SiteReadiness.Build(Ready(x => x with { Mode = SitePaymentMode.Gateway }))));
        Assert.True(SiteReadiness.CanActivate(SiteReadiness.Build(Ready(x => x with { Mode = SitePaymentMode.Gateway, GatewayReady = true }))));
    }

    [Fact]
    public void No_payment_needs_neither_deposit_nor_accounts()
        => Assert.True(SiteReadiness.CanActivate(SiteReadiness.Build(Ready(x => x with { Mode = SitePaymentMode.NoPayment, Deposit = 0, UsableAccounts = 0 }))));

    [Fact]
    public void Halls_without_shifts_and_missing_phone_only_warn_and_name_the_halls()
    {
        var list = SiteReadiness.Build(Ready(x => x with { HallsWithoutShifts = ["سالن ۱", "سالن ۲"], HasContact = false }));
        Assert.True(SiteReadiness.CanActivate(list));
        var shifts = list.Single(x => x.Key == "shifts");
        Assert.False(shifts.Done);
        Assert.False(shifts.Essential);
        Assert.Contains("سالن ۱، سالن ۲", shifts.Hint);
        Assert.False(list.Single(x => x.Key == "contact").Done);
    }

    [Theory]
    [InlineData(0, 20, 60, SitePaymentMode.NoPayment, true)]
    [InlineData(0, 20, 60, SitePaymentMode.Receipt, false)]
    [InlineData(-1, 20, 60, SitePaymentMode.NoPayment, false)]
    [InlineData(1000, 4, 60, SitePaymentMode.Receipt, false)]
    [InlineData(1000, 121, 60, SitePaymentMode.Receipt, false)]
    [InlineData(1000, 20, -1, SitePaymentMode.Receipt, false)]
    [InlineData(1000, 20, 10081, SitePaymentMode.Receipt, false)]
    [InlineData(1000, 5, 0, SitePaymentMode.Both, true)]
    public void Settings_are_range_checked(decimal deposit, int hold, int lead, SitePaymentMode mode, bool ok)
        => Assert.Equal(ok, SiteReadiness.CheckSettings(deposit, hold, lead, mode).Success);

    [Fact]
    public void A_topic_without_the_finalized_sms_only_warns_and_only_when_money_is_asked()
    {
        var withPayment = SiteReadiness.Build(Ready(x => x with { TopicsWithoutFinalizedSms = ["کودک"] }));
        var item = withPayment.Single(x => x.Key == "finalized-sms");
        Assert.False(item.Done);
        Assert.False(item.Essential);
        Assert.Contains("کودک", item.Hint);
        Assert.True(SiteReadiness.CanActivate(withPayment));

        var free = SiteReadiness.Build(Ready(x => x with { Mode = SitePaymentMode.NoPayment, Deposit = 0, TopicsWithoutFinalizedSms = ["کودک"] }));
        Assert.True(free.Single(x => x.Key == "finalized-sms").Done);
    }
}

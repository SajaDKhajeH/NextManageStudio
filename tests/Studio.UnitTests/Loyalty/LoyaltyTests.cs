using Studio.Application.Features.Loyalty;
using Studio.Application.Features.Loyalty.Commands.AdjustLoyaltyBalance;
using Studio.Application.Features.Loyalty.Commands.CreateLoyaltyCampaign;
using Studio.Application.Features.Loyalty.Commands.SaveLoyaltySettings;
using Studio.Application.Features.Loyalty.Queries.GetLoyaltyMembers;
using Studio.Application.Features.Settings.StudioSettings;
using Studio.Shared.Constants;

namespace Studio.UnitTests.Loyalty;

/// <summary>Loyalty club: input validation, wire formats, masking and the Settings.aspx switch.</summary>
public class LoyaltyTests
{
    private static CreateLoyaltyCampaignCommand ValidCampaign() => new()
    {
        Title = "جایزه معرفی",
        Event = "referral_settled",
        Target = "both",
        RewardCredit = 200_000,
        RewardPoints = 20,
        RewardCoupon = 5,
        Expiry = 90,
        MinAmount = 1_000_000,
        Budget = 10_000_000
    };

    [Fact]
    public void Valid_campaign_passes() =>
        Assert.True(new CreateLoyaltyCampaignCommandValidator().Validate(ValidCampaign()).IsValid);

    [Theory]
    [InlineData("event", "nope")]
    [InlineData("target", "everyone")]
    [InlineData("coupon", "101")]
    [InlineData("expiry", "0")]
    [InlineData("title", "")]
    public void Invalid_campaign_is_rejected(string field, string value)
    {
        var c = ValidCampaign();
        switch (field)
        {
        case "event": c.Event = value; break;
        case "target": c.Target = value; break;
        case "coupon": c.RewardCoupon = int.Parse(value); break;
        case "expiry": c.Expiry = int.Parse(value); break;
        case "title": c.Title = value; break;
        }
        Assert.False(new CreateLoyaltyCampaignCommandValidator().Validate(c).IsValid);
    }

    [Fact]
    public void Campaign_without_any_reward_is_rejected()
    {
        var c = ValidCampaign();
        c.RewardCredit = 0; c.RewardPoints = 0; c.RewardCoupon = 0;
        Assert.False(new CreateLoyaltyCampaignCommandValidator().Validate(c).IsValid);
    }

    [Theory]
    [InlineData("credit", 50000, "دلیل کافی برای اصلاح", true)]
    [InlineData("credit", -50000, "دلیل کافی برای اصلاح", true)]
    [InlineData("points", 10, "دلیل کافی برای اصلاح", true)]
    [InlineData("credit", 0, "دلیل کافی برای اصلاح", false)]
    [InlineData("coupon", 5, "دلیل کافی برای اصلاح", false)]
    [InlineData("credit", 100, "کوتاه", false)]
    [InlineData("points", 1.5, "دلیل کافی برای اصلاح", false)]
    public void Adjustment_validation(string type, double value, string reason, bool valid)
    {
        var cmd = new AdjustLoyaltyBalanceCommand { FamilyId = 1, Type = type, Value = (decimal)value, Reason = reason };
        Assert.Equal(valid, new AdjustLoyaltyBalanceCommandValidator().Validate(cmd).IsValid);
    }

    [Fact]
    public void Settings_sms_templates_accept_only_known_variables()
    {
        var ok = new SaveLoyaltySettingsCommand
        {
            Settings = new LoyaltySettingsDto
            {
                DefaultExpiry = 90,
                MinAmount = 0,
                PointRatio = 100000,
                PointValue = 0,
                SmsAward = "{name} {balance}",
                SmsExpire = "{date}",
                SmsWelcome = "{code}"
            }
        };
        var validator = new SaveLoyaltySettingsCommandValidator();
        Assert.True(validator.Validate(ok).IsValid);

        ok.Settings.SmsAward = "{nmae} سلام";
        Assert.False(validator.Validate(ok).IsValid);
    }

    [Fact]
    public void Mobile_is_masked_and_code_is_derived_from_the_family_id()
    {
        Assert.Equal("0912***001", LoyaltyRules.MaskMobile("09120000001"));
        Assert.Null(LoyaltyRules.MaskMobile(null));
        Assert.Equal("ST-00101", LoyaltyRules.Code(101));
        Assert.Equal(101, GetLoyaltyMembersQueryHandler.TryParseCode("ST-00101"));
        Assert.Null(GetLoyaltyMembersQueryHandler.TryParseCode("خانواده"));
    }

    [Fact]
    public void Event_wire_format_round_trips()
    {
        Assert.True(LoyaltyRules.TryParseEvent("third_project", out var e));
        Assert.Equal("third_project", LoyaltyRules.Wire(e));
        Assert.False(LoyaltyRules.TryParseEvent("ThirdProject", out _));
    }

    [Fact]
    public void Studio_settings_expose_and_keep_the_loyalty_switch()
    {
        Assert.False(StudioSettingsStore.Map(new Dictionary<string, string>()).LoyaltyClubEnabled);
        Assert.True(StudioSettingsStore.Map(new Dictionary<string, string> { [SettingKeys.LoyaltyClubEnabled] = "1" }).LoyaltyClubEnabled);
    }
}

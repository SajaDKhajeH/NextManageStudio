using Studio.Application.Features.Site;
using Studio.Domain.Entities;
using Xunit;

namespace Studio.UnitTests.Site;

public class SiteSmsTests
{
    [Fact]
    public void Every_default_text_passes_its_own_check_and_uses_only_its_placeholders()
    {
        foreach (var d in SiteSmsCatalog.All)
        {
            Assert.True(SiteSmsRules.CheckText(d.Kind, d.DefaultText).Success, d.Kind);
            Assert.True(d.DefaultText.Length <= SiteSmsCatalog.MaxTextLength, d.Kind);
        }
        Assert.Equal(SiteSmsCatalog.All.Count, SiteSmsCatalog.All.Select(x => x.Kind).Distinct().Count());
    }

    [Fact]
    public void A_text_with_a_typo_in_a_placeholder_is_refused_and_so_is_an_unclosed_one()
    {
        Assert.False(SiteSmsRules.CheckText(SiteSmsKinds.Booked, "سلام {{نمام}}").Success);
        Assert.False(SiteSmsRules.CheckText(SiteSmsKinds.Booked, "سلام {{نام").Success);
        // «علت» exists only where there is a reason to give.
        Assert.False(SiteSmsRules.CheckText(SiteSmsKinds.Booked, "{{علت}}").Success);
        Assert.True(SiteSmsRules.CheckText(SiteSmsKinds.Rejected, "{{علت}}").Success);
        Assert.False(SiteSmsRules.CheckText("nonsense", "x").Success);
        Assert.False(SiteSmsRules.CheckText(SiteSmsKinds.Booked, new string('ا', SiteSmsCatalog.MaxTextLength + 1)).Success);
    }

    [Fact]
    public void Render_fills_values_and_leaves_no_double_spaces_for_a_missing_one()
    {
        var text = SiteSmsRules.Render("سلام {{نام}} عزیز. {{علت}} با ما تماس بگیرید.",
            new Dictionary<string, string> { ["نام"] = " سارا ", ["علت"] = null });
        Assert.Equal("سلام سارا عزیز. با ما تماس بگیرید.", text);
    }

    [Fact]
    public void A_customer_name_cannot_inject_a_placeholder_into_the_text()
    {
        var text = SiteSmsRules.Render("{{نام}} - {{کد پیگیری}}", new Dictionary<string, string> { ["نام"] = "{{کد پیگیری}}", ["کد پیگیری"] = "AB12" });
        // Values are inserted as text; the second pass only sees what the template itself held.
        Assert.DoesNotContain("{{نام}}", text);
    }

    [Fact]
    public void Numbers_accept_persian_digits_and_any_separator_and_drop_duplicates()
    {
        var (valid, invalid) = SiteSmsRules.ParseNumbers("۰۹۱۲۳۴۵۶۷۸۹, 09123456789\n+989121112233 abc");
        Assert.Equal(["09123456789", "09121112233"], valid);
        Assert.Equal(["abc"], invalid);
        Assert.False(SiteSmsRules.CheckNumbers("09123456789 12").Success);
        Assert.False(SiteSmsRules.CheckNumbers("09120000001 09120000002 09120000003 09120000004 09120000005 09120000006").Success);
        Assert.True(SiteSmsRules.CheckNumbers("").Success);
        Assert.True(SiteSmsRules.CheckNumbers(null).Success);
    }

    [Fact]
    public void Plan_follows_the_table_of_the_plan()
    {
        Assert.Equal([(SiteSmsKinds.Booked, false), (SiteSmsKinds.NewRequest, true)], SiteSmsPlan.For(SiteSmsEvent.SubmittedNoPayment).Select(x => (x.Kind, x.ToStaff)));
        Assert.Equal([(SiteSmsKinds.ReceiptReceived, false), (SiteSmsKinds.NewRequest, true)], SiteSmsPlan.For(SiteSmsEvent.SubmittedWithReceipt).Select(x => (x.Kind, x.ToStaff)));
        Assert.Equal([(SiteSmsKinds.NewRequest, true)], SiteSmsPlan.For(SiteSmsEvent.GatewayPaid).Select(x => (x.Kind, x.ToStaff)));
        Assert.Equal([(SiteSmsKinds.Rejected, false)], SiteSmsPlan.For(SiteSmsEvent.ReceiptRejected).Select(x => (x.Kind, x.ToStaff)));
    }

    [Fact]
    public void Null_means_the_default_empty_means_off_and_a_custom_text_wins()
    {
        var p = new SiteProfile();
        Assert.Equal(SiteSmsCatalog.Find(SiteSmsKinds.Booked).DefaultText, SiteSmsCatalog.Effective(p, SiteSmsKinds.Booked));
        p.SmsBookedText = "";
        Assert.Null(SiteSmsCatalog.Effective(p, SiteSmsKinds.Booked));
        p.SmsBookedText = "  سلام  ";
        Assert.Equal("سلام", SiteSmsCatalog.Effective(p, SiteSmsKinds.Booked));
        Assert.Equal(SiteSmsCatalog.Find(SiteSmsKinds.Rejected).DefaultText, SiteSmsCatalog.Effective(null, SiteSmsKinds.Rejected));
    }

    [Fact]
    public void Failed_sends_wait_longer_each_time()
    {
        var now = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        Assert.True(SiteSmsRules.IsDue(null, 0, now));
        Assert.False(SiteSmsRules.IsDue(now.AddMinutes(-1), 1, now));
        Assert.True(SiteSmsRules.IsDue(now.AddMinutes(-2), 1, now));
        Assert.False(SiteSmsRules.IsDue(now.AddMinutes(-5), 3, now));
        Assert.True(SiteSmsRules.IsDue(now.AddMinutes(-6), 3, now));
    }
}

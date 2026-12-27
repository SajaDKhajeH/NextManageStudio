using Studio.Application.Features.Site.Leads;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Site;

/// <summary>What an anonymous visitor typed on the website, as staff see it, and what the endpoint asks of a request and a key.</summary>
public class SiteLeadTextTests
{
    private static ReceiveSiteLeadCommand Lead() => new()
    {
        Id = Guid.NewGuid(),
        ReferenceCode = "ST-1042",
        Kind = "Samples",
        Source = "SocialNetwork",
        FullName = "نرگس احمدی",
        Mobile = "09121234567",
        Service = "فیلم عروسی",
        EventDate = "نیمه شهریور",
        City = "کرج",
        Message = "سلام\r\nلطفاً تماس بگیرید",
        CreatedAt = new DateTimeOffset(2026, 12, 24, 21, 0, 0, TimeSpan.Zero)
    };

    [Theory]
    [InlineData("نرگس احمدی", "نرگس", "احمدی")]
    [InlineData("  نرگس   سادات  احمدی ", "نرگس", "سادات احمدی")]
    [InlineData("نرگس", "نرگس", "-")]
    public void A_name_is_split_into_first_and_last(string fullName, string first, string last)
        => Assert.Equal((first, last), SiteLeadText.SplitName(fullName));

    [Fact]
    public void Long_names_fit_the_columns()
    {
        var (first, last) = SiteLeadText.SplitName(new string('ا', 90) + " " + new string('ب', 90));
        Assert.True(first.Length <= SiteLeadText.NamePartMaxLength && last.Length <= SiteLeadText.NamePartMaxLength);
        Assert.EndsWith("…", first);
    }

    [Fact]
    public void The_description_has_one_line_per_answer()
        => Assert.Equal(
            """
            [درخواست از وب‌سایت - شماره تأیید نشده]
            نوع درخواست: دیدن نمونه فیلم
            راه ارتباط: شبکه اجتماعی
            نام: نرگس احمدی
            موبایل: 09121234567
            خدمت: فیلم عروسی
            تاریخ مراسم: نیمه شهریور
            شهر: کرج
            کد پیگیری سایت: ST-1042
            زمان ثبت در سایت: 1405/10/04 - 00:30
            پیام: سلام
            لطفاً تماس بگیرید
            """.ReplaceLineEndings("\n"), SiteLeadText.Describe(Lead(), "09121234567"));

    [Fact]
    public void Missing_answers_have_no_line()
    {
        var lead = Lead();
        (lead.Service, lead.EventDate, lead.City, lead.Message, lead.CreatedAt, lead.Source) = (null, "", "  ", null, default(DateTimeOffset), null);

        var text = SiteLeadText.Describe(lead, "09121234567");

        Assert.Equal(5, text.Split('\n').Length);
        Assert.DoesNotContain("خدمت", text);
    }

    [Fact]
    public void Text_of_a_visitor_never_becomes_markup_or_a_fake_line()
    {
        var lead = Lead();
        lead.Message = "<img src=x onerror=alert(1)>\u202E\u0000";
        lead.City = "کرج\nموبایل: 09120000000";

        var text = SiteLeadText.Describe(lead, "09121234567");

        Assert.DoesNotContain(text, c => c is '<' or '>' or '\u202E' or '\0');
        Assert.Contains("\nشهر: کرج موبایل: 09120000000\n", text);
        Assert.Single(text.Split('\n'), l => l.StartsWith("موبایل:"));
    }

    [Fact]
    public void Too_long_a_message_is_cut_not_refused()
    {
        var lead = Lead();
        lead.Message = string.Concat(Enumerable.Repeat("😀", 5000));

        var text = SiteLeadText.Describe(lead, "09121234567");

        Assert.True(text.Length <= SiteLeadText.DescriptionMaxLength);
        Assert.EndsWith("😀…", text);
    }

    [Theory]
    [InlineData("09121234567", "نرگس", true)]
    [InlineData("۰۹۱۲۱۲۳۴۵۶۷", "نرگس", true)]
    [InlineData("+989121234567", "نرگس", true)]
    [InlineData("02612345678", "نرگس", false)]
    [InlineData(null, "نرگس", false)]
    [InlineData("09121234567", " \n", false)]
    [InlineData("09121234567", null, false)]
    public void Only_what_a_customer_needs_is_required(string? mobile, string? name, bool valid)
        => Assert.Equal(valid, new ReceiveSiteLeadCommandValidator().Validate(
            new ReceiveSiteLeadCommand { Id = Guid.NewGuid(), Mobile = mobile, FullName = name }).IsValid);

    [Fact]
    public void The_id_is_required()
        => Assert.False(new ReceiveSiteLeadCommandValidator().Validate(new ReceiveSiteLeadCommand { Mobile = "09121234567", FullName = "ن" }).IsValid);

    [Theory]
    [InlineData("6f1c0b2d9e8a47535d2f6a1b0c9d8e7f6f1c0b2d9e8a47535d2f6a1b0c9d8e7f", true)]
    [InlineData("0_a-studio-with-a-very-long-address.studiomanagement.ir_0", false)]
    [InlineData("0_example.ir_0", false)]
    [InlineData("short-key", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Keys_that_follow_from_the_domain_are_not_proof(string? key, bool unguessable)
        => Assert.Equal(unguessable, TenantApiKey.IsUnguessable(key));
}

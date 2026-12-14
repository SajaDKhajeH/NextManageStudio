using Studio.Application.Features.CustomerProfile;
using Studio.Shared.Extentions;

namespace Studio.UnitTests.CustomerProfile;

public class CustomerProfileRulesTests
{
    private static ProfileOccasion Occasion(string original, string today)
        => CustomerProfileRules.Occasion("t", "p", original, today.ToMiladi());

    [Theory]
    [InlineData("1400/07/10", "1405/07/10", "1405/07/10", 0)]   // today
    [InlineData("1400/07/09", "1405/07/10", "1406/07/09", 364)] // yesterday → next year
    [InlineData("1400/01/01", "1405/12/29", "1406/01/01", 1)]   // year rollover
    [InlineData("1399/12/30", "1405/12/28", "1405/12/29", 1)]   // 30 Esfand in a common year → 29
    [InlineData("1399/12/30", "1408/12/01", "1408/12/30", 29)]  // leap year keeps 30
    [InlineData("۱۴۰۰/۰۷/۱۰", "1405/07/09", "1405/07/10", 1)]   // Persian digits
    public void Next_occurrence(string original, string today, string next, int days)
    {
        var result = Occasion(original, today);
        Assert.Equal((next, days), (result.NextDate, result.DaysUntil));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1400/13/01")]
    [InlineData("1400/12/30")] // not a leap year: the day never existed
    [InlineData("abc")]
    [InlineData("1500/01/01")] // in the future
    public void No_reminder_for_missing_or_invalid_dates(string original)
        => Assert.Null(Occasion(original, "1405/07/10"));

    private static List<ProfileRow> Rows() =>
    [
        new() { Title = "عکاسی كودك", DateKey = "1405/07/01", FilterType = "a" },
        new() { Title = "آلبوم", DateKey = "1405/07/15", FilterType = "b" },
        new() { Title = "فیلم", DateKey = "1405/08/01", FilterType = "a" }
    ];

    private static (ProfileList List, string Error) Page(int pageIndex = 1, int pageSize = 20, string q = null, string type = null,
        string from = null, string to = null)
        => CustomerProfileRules.Page(1, "projects", Rows(), null, null, pageIndex, pageSize, q, type, from, to);

    [Fact]
    public void Filters_are_inclusive_normalized_and_counted_before_paging()
    {
        Assert.Equal(1, Page(q: "کودک").List.TotalCount);
        Assert.Equal(2, Page(type: "a").List.TotalCount);
        Assert.Equal(2, Page(from: "۱۴۰۵/۰۷/۰۱", to: "1405/07/15").List.TotalCount);
        var second = Page(pageIndex: 2, pageSize: 2).List;
        Assert.Equal((3, 1), (second.TotalCount, second.Rows.Count));
        Assert.Empty(Page(pageIndex: int.MaxValue, pageSize: 100).List.Rows);
        Assert.Equal(["a", "b"], Page().List.TypeOptions.Select(o => o.Value));
    }

    [Theory]
    [InlineData(0, 20, null, null)]
    [InlineData(1, 101, null, null)]
    [InlineData(1, 20, "1405/12/30", null)]
    [InlineData(1, 20, "1405/08/01", "1405/07/01")]
    public void Invalid_input_is_refused_not_widened(int pageIndex, int pageSize, string from, string to)
        => Assert.NotNull(Page(pageIndex, pageSize, from: from, to: to).Error);

    [Theory]
    [InlineData("لینک: https://x.ir/s?t=abc پایان", "لینک: [پیوند] پایان")]
    [InlineData("studio.ir/r.aspx?invoice=123", "[پیوند]")]
    [InlineData("تاریخ 1405/07/10 ساعت 10:00", "تاریخ 1405/07/10 ساعت 10:00")]
    public void Links_are_removed_from_messages(string text, string expected)
        => Assert.Equal(expected, CustomerProfileRules.HideLinks(text));

    [Fact]
    public void Disabled_modules_are_not_offered()
    {
        var sections = CustomerProfileRules.AllowedSections(loyalty: false, surveys: false, alerts: false);
        Assert.Equal(12, sections.Count);
        Assert.Contains("overview", sections);
        Assert.DoesNotContain("loyalty", sections);
    }
}

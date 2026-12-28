using Studio.Application.Features.Families.Occasions;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.UnitTests.Families;

public class OccasionRulesTests
{
    [Theory]
    [InlineData("1400/07/10", "1405/07/10", 0, 1405)]
    [InlineData("1400/07/10", "1405/07/09", 0, null)]
    [InlineData("1400/07/10", "1405/07/05", 5, 1405)]
    [InlineData("1400/07/10", "1405/07/04", 5, null)]
    [InlineData("1400/07/10", "1405/07/11", 5, null)]
    [InlineData("1400/01/03", "1405/12/27", 10, 1406)] // window over the new year
    [InlineData("1399/12/30", "1405/12/29", 0, 1405)]  // 30 Esfand in a common year
    [InlineData("1405/07/10", "1405/07/10", 5, null)]  // the day itself is not an anniversary
    [InlineData("1406/07/10", "1405/07/10", 5, null)]  // engaged: the date is still ahead
    [InlineData("", "1405/07/10", 5, null)]
    [InlineData(null, "1405/07/10", 5, null)]
    public void Yearly(string? date, string today, int lead, int? year)
        => Assert.Equal(year, OccasionRules.AnniversaryYear(date, today.ToMiladi(), lead));

    [Theory]
    [InlineData("1405/01/15", 1, "1405/02/15", 0, true)]
    [InlineData("1405/10/11", 1, "1405/11/11", 0, true)] // Gregorian: 1 Jan → 31 Jan, zero months apart
    [InlineData("1405/06/31", 1, "1405/07/30", 0, true)] // Mehr has no 31st
    [InlineData("1405/09/15", 4, "1406/01/15", 0, true)] // next year
    [InlineData("1405/01/15", 2, "1405/03/05", 10, true)]
    [InlineData("1405/01/15", 2, "1405/03/04", 10, false)]
    [InlineData("1405/01/15", 2, "1405/03/16", 10, false)]
    [InlineData("1405/01/15", 2, "1405/02/15", 0, false)]
    [InlineData("bad", 2, "1405/02/15", 0, false)]
    public void Monthly(string birth, int months, string today, int lead, bool due)
        => Assert.Equal(due, OccasionRules.IsMonthAnniversaryDue(birth, months, today.ToMiladi(), lead));

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(10, true)]
    [InlineData(11, false)]
    public void Lead_days_are_limited(int days, bool valid) => Assert.Equal(valid, OccasionRules.IsValidLeadDays(days));

    [Fact]
    public void Lead_days_belong_to_the_children_and_wedding_messages()
    {
        Assert.True(OccasionRules.AllowsLeadDays(NotificationTemplateKeys.WeddingAnniversary));
        Assert.True(OccasionRules.AllowsLeadDays(NotificationTemplateKeys.Mahgard.Year));
        Assert.False(OccasionRules.AllowsLeadDays(NotificationTemplateKeys.FatherBirthDate));
        Assert.Equal(11, OccasionRules.MonthOf(NotificationTemplateKeys.Mahgard._11));
        Assert.Null(OccasionRules.MonthOf(NotificationTemplateKeys.Mahgard.Year));
    }
}

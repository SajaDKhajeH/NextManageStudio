using System.Globalization;
using Studio.Application.Features.Holidays;

namespace Studio.UnitTests.Holidays;

public class OfficialHolidayCatalogTests
{
    private static readonly PersianCalendar Persian = new();
    private static readonly HijriCalendar Hijri = new();

    // Lunar occasions: (month, day). The last day of Safar is 29 or 30, so 29 is enough for a two-day tolerance.
    private static readonly Dictionary<string, (int Month, int Day)> Lunar = new()
    {
        ["شهادت امام جعفر صادق (ع)"] = (10, 25),
        ["عید قربان"] = (12, 10),
        ["عید غدیر خم"] = (12, 18),
        ["رحلت امام خمینی و عید غدیر خم"] = (12, 18),
        ["تاسوعای حسینی"] = (1, 9),
        ["عاشورای حسینی"] = (1, 10),
        ["اربعین حسینی"] = (2, 20),
        ["رحلت پیامبر (ص) و شهادت امام حسن (ع)"] = (2, 28),
        ["شهادت امام رضا (ع)"] = (2, 29),
        ["شهادت امام حسن عسکری (ع)"] = (3, 8),
        ["ولادت پیامبر (ص) و امام صادق (ع)"] = (3, 17),
        ["شهادت حضرت فاطمه (س)"] = (6, 3),
        ["ولادت امام علی (ع)"] = (7, 13),
        ["مبعث پیامبر (ص)"] = (7, 27),
        ["ولادت امام زمان (عج)"] = (8, 15),
        ["شهادت امام علی (ع)"] = (9, 21),
        ["عید فطر"] = (10, 1),
        ["تعطیلی عید فطر"] = (10, 2),
    };

    private static readonly Dictionary<string, string[]> Solar = new()
    {
        ["عید نوروز"] = ["01/01", "01/02", "01/03", "01/04"],
        ["روز جمهوری اسلامی"] = ["01/12"],
        ["روز طبیعت"] = ["01/13"],
        ["رحلت امام خمینی"] = ["03/14"],
        ["رحلت امام خمینی و عید غدیر خم"] = ["03/14"],
        ["قیام ۱۵ خرداد"] = ["03/15"],
        ["پیروزی انقلاب اسلامی"] = ["11/22"],
        ["ملی شدن صنعت نفت"] = ["12/29"],
    };

    private static DateTime ToGregorian(string date)
    {
        var parts = date.Split('/').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        return Persian.ToDateTime(parts[0], parts[1], parts[2], 0, 0, 0, 0);
    }

    [Fact]
    public void Dates_are_padded_latin_valid_unique_and_sorted()
    {
        var dates = OfficialHolidayCatalog.All.Select(x => x.Date).ToList();

        Assert.All(dates, d => Assert.Matches("^[0-9]{4}/[0-9]{2}/[0-9]{2}$", d));
        Assert.All(dates, d => ToGregorian(d));
        Assert.Equal(dates.Distinct().Order(StringComparer.Ordinal), dates);
    }

    [Fact]
    public void Solar_occasions_are_on_their_fixed_day()
    {
        foreach (var year in OfficialHolidayCatalog.All.GroupBy(x => x.Date[..4]))
            foreach (var (title, days) in Solar.Where(s => !s.Key.StartsWith("رحلت امام خمینی")))
                Assert.Equal(days, year.Where(x => x.Title == title).Select(x => x.Date[5..]));

        Assert.All(OfficialHolidayCatalog.All.Where(x => x.Title.StartsWith("رحلت امام خمینی")), x => Assert.EndsWith("/03/14", x.Date));
    }

    /// <summary>Guards against a typing mistake: the arithmetic lunar calendar is at most two days away from the observed one.</summary>
    [Fact]
    public void Lunar_occasions_are_close_to_the_arithmetic_lunar_calendar()
    {
        foreach (var item in OfficialHolidayCatalog.All.Where(x => Lunar.ContainsKey(x.Title)))
        {
            var (month, day) = Lunar[item.Title];
            var actual = ToGregorian(item.Date);
            var expected = Hijri.ToDateTime(Hijri.GetYear(actual), month, day, 0, 0, 0, 0);

            Assert.True(Math.Abs((actual - expected).TotalDays) <= 2, $"{item.Date} {item.Title}: expected about {expected:yyyy-MM-dd}, got {actual:yyyy-MM-dd}");
        }
    }

    [Fact]
    public void Every_year_has_every_occasion_and_no_unknown_title()
    {
        Assert.All(OfficialHolidayCatalog.All, x => Assert.True(Lunar.ContainsKey(x.Title) || Solar.ContainsKey(x.Title), x.Title));

        foreach (var year in OfficialHolidayCatalog.All.GroupBy(x => x.Date[..4]))
        {
            var titles = year.Select(x => x.Title).ToHashSet();
            var missing = Lunar.Keys.Union(Solar.Keys).Where(t => !titles.Contains(t) && !titles.Any(other => other.Contains(t)))
                .Where(t => t != "رحلت امام خمینی و عید غدیر خم");
            Assert.Empty(missing);
        }
    }
}

using Studio.Domain.Entities;

namespace Studio.UnitTests.Site;

public class BookingPatternTests
{
    [Fact]
    public void The_four_fixed_paths_have_the_keys_the_panel_and_the_site_use()
        => Assert.Equal(["child", "family", "maternity", "portrait"], BookingPatternKinds.All.Select(BookingPatternKinds.Key));

    [Fact]
    public void Every_path_has_a_distinct_default_name_and_all_enum_values_are_listed()
    {
        Assert.Equal(Enum.GetValues<BookingPatternKind>().Order(), BookingPatternKinds.All.Order());
        Assert.Equal(4, BookingPatternKinds.All.Select(BookingPatternKinds.DefaultTitle).Distinct().Count());
    }
}

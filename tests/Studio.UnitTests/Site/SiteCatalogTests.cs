using Studio.Application.Features.Site.Public;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Site;

public class SiteCatalogTests
{
    private static readonly Dictionary<long, BookingPattern> Patterns = new()
    {
        [1] = new() { Id = 1, Kind = BookingPatternKind.Child, Title = "کودک", Active = true },
        [2] = new() { Id = 2, Kind = BookingPatternKind.Portrait, Title = "پرتره", Active = true },
        [3] = new() { Id = 3, Kind = BookingPatternKind.Family, Title = "خانوادگی", Active = false },
    };

    private static readonly SiteTopic Topic = new() { Id = 10, ItemId = 100, Shown = true, PatternId = 1 };
    private static SiteCatalog.ItemRow Hall(long id, long? parent, bool active = true) => new(id, "H" + id, active, parent);
    private static SiteCatalog.ItemRow Loc(long id, bool active = true) => new(id, "L" + id, active, null);
    private static HallTopic Row(long hall, long? over = null, bool active = true, long topic = 10)
        => new() { HallId = hall, SiteTopicId = topic, PatternOverrideId = over, Active = active };

    private static readonly Dictionary<long, LocationProfile> Profiles = new()
    {
        [1] = new() { ItemId = 1, City = " تهران ", Address = "خیابان" },
        [2] = new() { ItemId = 2, City = "کرج", Address = "" },
    };

    private static List<SiteLocationDto> Offered(HallTopic[] rows, SiteCatalog.ItemRow[] halls, SiteCatalog.ItemRow[] locations)
        => SiteCatalog.OfferedLocations(Topic, Patterns, rows, halls, locations, Profiles);

    [Fact]
    public void A_hall_is_offered_under_its_complete_branch_with_the_effective_pattern()
    {
        var result = Offered([Row(5), Row(6, over: 2)], [Hall(5, 1), Hall(6, 1)], [Loc(1)]);

        var location = Assert.Single(result);
        Assert.Equal("تهران", location.City);
        Assert.Equal(["child", "portrait"], location.Halls.Select(h => h.PatternKey));
    }

    [Fact]
    public void Incomplete_settings_are_never_shown()
    {
        // branch without an address; inactive branch; inactive hall; hall without its own row; hall row switched off;
        // the hall's own path switched off (no silent fallback); hall without a branch
        Assert.Empty(Offered([Row(5)], [Hall(5, 2)], [Loc(2)]));
        Assert.Empty(Offered([Row(5)], [Hall(5, 1)], [Loc(1, active: false)]));
        Assert.Empty(Offered([Row(5)], [Hall(5, 1, active: false)], [Loc(1)]));
        Assert.Empty(Offered([], [Hall(5, 1)], [Loc(1)]));
        Assert.Empty(Offered([Row(5, active: false)], [Hall(5, 1)], [Loc(1)]));
        Assert.Empty(Offered([Row(5, over: 3)], [Hall(5, 1)], [Loc(1)]));
        Assert.Empty(Offered([Row(5)], [Hall(5, null)], [Loc(1)]));
    }

    [Fact]
    public void Rows_of_another_type_do_not_leak_in()
        => Assert.Empty(Offered([Row(5, topic: 11)], [Hall(5, 1)], [Loc(1)]));
}

using Studio.Application.Features.Site;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Site;

public class SiteBookingRulesTests
{
    private static readonly Dictionary<long, BookingPattern> Patterns = new()
    {
        [1] = new() { Id = 1, Kind = BookingPatternKind.Child, Title = "c", Active = true },
        [2] = new() { Id = 2, Kind = BookingPatternKind.Family, Title = "f", Active = true },
        [3] = new() { Id = 3, Kind = BookingPatternKind.Portrait, Title = "p", Active = false },
    };

    private static SiteTopic Topic(long? pattern, bool shown = true) => new() { Shown = shown, PatternId = pattern };
    private static HallTopic Hall(bool active = true) => new() { Active = active };

    [Fact]
    public void The_path_is_the_type_s_own()
    {
        Assert.Equal(1, SiteBookingRules.EffectivePattern(Topic(1), Patterns).Id);
        Assert.Equal(2, SiteBookingRules.EffectivePattern(Topic(2), Patterns).Id);
        Assert.Null(SiteBookingRules.EffectivePattern(null, Patterns));
    }

    [Theory]
    [InlineData(null, false)]   // nothing chosen
    [InlineData(3L, false)]     // path switched off
    [InlineData(99L, false)]    // unknown path
    [InlineData(1L, true)]
    [InlineData(2L, true)]
    public void An_incomplete_setting_is_not_offered(long? topicPattern, bool offered)
        => Assert.Equal(offered, SiteBookingRules.IsHallOffered(Topic(topicPattern), Hall(), Patterns));

    [Fact]
    public void Hidden_types_and_inactive_rows_are_not_offered()
    {
        Assert.False(SiteBookingRules.IsTopicOffered(Topic(1, shown: false), Patterns));
        Assert.False(SiteBookingRules.IsTopicOffered(null, Patterns));
        Assert.False(SiteBookingRules.IsHallOffered(Topic(1), Hall(active: false), Patterns));
        Assert.False(SiteBookingRules.IsHallOffered(Topic(1), null, Patterns));
        Assert.True(SiteBookingRules.IsTopicOffered(Topic(1), Patterns));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(10, true)]
    [InlineData(480, true)]
    [InlineData(9, false)]
    [InlineData(481, false)]
    public void Slot_length_is_bounded(int? minutes, bool ok)
        => Assert.Equal(ok, SiteBookingRules.CheckSlotMinutes(minutes).Success);

    [Fact]
    public void Only_a_project_type_and_a_hall_can_be_used_for_them()
    {
        Assert.True(SiteBookingRules.CheckProjectType(new Item { CategoryId = (short)Categories.ProjectType }).Success);
        Assert.False(SiteBookingRules.CheckProjectType(new Item { CategoryId = (short)Categories.Hall }).Success);
        Assert.False(SiteBookingRules.CheckProjectType(null).Success);
        Assert.True(SiteBookingRules.CheckHall(new Item { CategoryId = (short)Categories.Hall }).Success);
        Assert.False(SiteBookingRules.CheckHall(new Item { CategoryId = (short)Categories.Location }).Success);
    }
}

public class LocationRulesTests
{
    [Fact]
    public void A_branch_needs_city_and_address_to_be_shown()
    {
        Assert.True(SiteBookingRules.IsLocationComplete(new LocationProfile { City = "تهران", Address = "خیابان" }));
        Assert.False(SiteBookingRules.IsLocationComplete(new LocationProfile { City = "تهران", Address = " " }));
        Assert.False(SiteBookingRules.IsLocationComplete(null));
        Assert.False(SiteBookingRules.CheckLocationText("", "x").Success);
        Assert.False(SiteBookingRules.CheckLocationText("c", new string('a', 501)).Success);
        Assert.True(SiteBookingRules.CheckLocationText(" شیراز ", "آدرس").Success);
        Assert.False(SiteBookingRules.CheckLocation(new Item { CategoryId = (short)Studio.Domain.Enums.Categories.Hall }).Success);
        Assert.True(SiteBookingRules.CheckLocation(new Item { CategoryId = (short)Studio.Domain.Enums.Categories.Location }).Success);
    }
}

using Studio.Application.Features.Tracks.Queries.GetTrackManageGrid;

namespace Studio.UnitTests.Validation;

/// <summary>ManageTracking.aspx list query: paging bounds and Shamsi next-follow-up range.</summary>
public class TrackManageGridQueryValidatorTests
{
    private readonly GetTrackManageGridQueryValidator _validator = new();

    [Fact]
    public void Defaults_are_valid()
        => Assert.True(_validator.Validate(new GetTrackManageGridQuery()).IsValid);

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(0, 0)]
    [InlineData(0, 201)]
    public void Invalid_paging_is_rejected(int pageIndex, int pageSize)
        => Assert.False(_validator.Validate(new GetTrackManageGridQuery { PageIndex = pageIndex, PageSize = pageSize }).IsValid);

    [Fact]
    public void Max_page_size_is_accepted_for_export()
        => Assert.True(_validator.Validate(new GetTrackManageGridQuery { PageSize = 200 }).IsValid);

    [Theory]
    [InlineData("abc", null)]
    [InlineData(null, "1405/13/40")]
    [InlineData("1405/08/30", "1405/08/01")]
    public void Invalid_or_reversed_next_dates_are_rejected(string from, string to)
        => Assert.False(_validator.Validate(new GetTrackManageGridQuery { NextFrom = from, NextTo = to }).IsValid);

    [Fact]
    public void Valid_next_date_range_is_accepted()
        => Assert.True(_validator.Validate(new GetTrackManageGridQuery { NextFrom = "1405/08/01", NextTo = "1405/08/30" }).IsValid);
}

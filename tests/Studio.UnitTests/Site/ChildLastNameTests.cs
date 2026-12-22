using Studio.Application.Features.Families.Commands.Shared;

namespace Studio.UnitTests.Site;

public class ChildLastNameTests
{
    [Theory]
    [InlineData("آرین", null, "رضایی", "آرین رضایی")]      // nothing entered: as before
    [InlineData("آرین", " ", "رضایی", "آرین رضایی")]
    [InlineData("آرین", " کریمی ", "رضایی", "آرین کریمی")]  // the child's own wins
    [InlineData("آرین", null, null, "آرین")]
    public void The_childs_own_last_name_is_preferred_in_documents(string first, string own, string father, string expected)
        => Assert.Equal(expected, ChildNames.FullName(first, own, father));

    [Fact]
    public void Stored_names_are_trimmed_blank_means_none_and_never_exceed_the_column()
    {
        Assert.Null(ChildNames.Clean(null));
        Assert.Null(ChildNames.Clean("   "));
        Assert.Equal("کریمی", ChildNames.Clean(" کریمی "));
        Assert.Equal(59, ChildNames.Clean(new string('a', 100)).Length);
    }
}

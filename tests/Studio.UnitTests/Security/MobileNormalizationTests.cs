using Studio.Shared.Extentions;

namespace Studio.UnitTests.Security;

/// <summary>SEC-A05: every accepted spelling of a mobile is one number for lookups and throttling.</summary>
public class MobileNormalizationTests
{
    [Theory]
    [InlineData("09132391801", "09132391801")]
    [InlineData("9132391801", "09132391801")]
    [InlineData("+989132391801", "09132391801")]
    [InlineData("00989132391801", "09132391801")]
    [InlineData("  09132391801 ", "09132391801")]
    public void Accepted_forms_normalize_to_09(string input, string expected)
        => Assert.Equal(expected, input.NormalizeMobile());

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0912123456")]     // too short
    [InlineData("091323918018")]   // too long
    [InlineData("0812123456")]
    [InlineData("0912123456a")]
    [InlineData("+18005550100")]
    public void Anything_else_is_not_a_mobile(string input)
        => Assert.Null(input.NormalizeMobile());
}

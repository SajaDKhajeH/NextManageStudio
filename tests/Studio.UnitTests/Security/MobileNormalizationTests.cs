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
    [InlineData("۰۹۱۳۲۳۹۱۸۰۱", "09132391801")]   // APP-205: Persian digits
    [InlineData("0913 239 1801", "09132391801")]
    [InlineData("0913-239-1801", "09132391801")]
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

    /// <summary>APP-205: "valid" means the canonical form only (was: StartsWith("09") and 11 chars, any characters).</summary>
    [Theory]
    [InlineData("09132391801", true)]
    [InlineData("0913239180a", false)]
    [InlineData("+989132391801", false)]
    [InlineData(null, false)]
    public void IsValidMobile_is_strict(string input, bool valid)
        => Assert.Equal(valid, input.IsValidMobile());
}

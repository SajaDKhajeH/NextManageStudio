using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Tenancy;

public class OriginHostTests
{
    [Theory]
    [InlineData("panel.example.com", "panel.example.com")]
    [InlineData("https://www.Example.com/", "example.com")]
    [InlineData("http://example.com:80", "example.com")]
    [InlineData("https://example.com:443", "example.com")]
    [InlineData("http://localhost:57706", "localhost:57706")]
    [InlineData("localhost:57706", "localhost:57706")]
    [InlineData("  www.studio.ir  ", "studio.ir")]
    public void Normalizes_hosts_and_urls(string input, string expected)
        => Assert.Equal(expected, OriginHost.Normalize(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("http://")]
    public void Returns_null_for_unusable_input(string? input)
        => Assert.Null(OriginHost.Normalize(input));
}

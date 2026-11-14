using Studio.Api.Options;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Tenancy;

/// <summary>Tenant origin used for payment links and gateway callbacks (scheme + host + port must survive).</summary>
public class TenantOriginTests
{
    [Theory]
    [InlineData("panel.example.ir", "https", "https://panel.example.ir")]          // bare host → default scheme
    [InlineData("panel.example.ir", "http", "http://panel.example.ir")]
    [InlineData("http://localhost:57706", "https", "http://localhost:57706")]       // explicit http kept, port kept
    [InlineData("localhost:44381", "https", "https://localhost:44381")]             // bare host:port
    [InlineData("HTTPS://Panel.Example.ir", "http", "https://panel.example.ir")]    // case-insensitive scheme
    [InlineData("  https://panel.example.ir/  ", "http", "https://panel.example.ir")] // whitespace + trailing slash
    [InlineData("https://panel.example.ir/some/path?x=1", "http", "https://panel.example.ir")]
    [InlineData("https://panel.example.ir:443", "http", "https://panel.example.ir")] // default port dropped
    public void Normalizes_to_absolute_origin(string stored, string defaultScheme, string expected)
        => Assert.Equal(expected, TenantOrigin.Normalize(stored, defaultScheme));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ftp://panel.example.ir")]
    [InlineData("https://")]
    public void Rejects_unusable_domains(string? stored)
        => Assert.Null(TenantOrigin.Normalize(stored, "https"));

    [Theory]
    [InlineData("http://localhost:57706/r?r=abc", "http://localhost:57706")]
    [InlineData("https://panel.example.ir/r?r=abc", "https://panel.example.ir")]
    public void Origin_of_a_link_keeps_scheme_and_port(string url, string expected)
        => Assert.Equal(expected, TenantOrigin.OfUrl(url));

    [Fact]
    public void Callback_is_built_on_the_same_origin_as_the_payment_link()
    {
        var domain = TenantOrigin.Normalize("http://localhost:57706", "https")!;
        var paymentLink = $"{domain}/r?r=token";                       // PaymentUrlFactory
        var callback = $"{TenantOrigin.OfUrl(paymentLink)}/PayResult?t=1"; // CreateOnlinePayment / UrlClick

        Assert.Equal("http://localhost:57706/PayResult?t=1", callback);
    }

    [Fact]
    public void Cors_options_have_no_hardcoded_origins()
        => Assert.Empty(new TenantCorsOptions().AdditionalOrigins);
}

using Studio.Application.Features.Tenants;
using Studio.Application.Common;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Tenancy;

public class WebsiteHostTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("-")]
    [InlineData(" - ")]
    public void Blank_and_dash_mean_no_website(string? value)
    {
        Assert.True(WebsiteHost.IsNone(value));
        Assert.Null(WebsiteHost.Normalize(value));
    }

    [Fact]
    public void The_legacy_dash_would_otherwise_be_read_as_a_host()
        => Assert.Equal("-", OriginHost.Normalize("-")); // why WebsiteHost must filter it first

    [Theory]
    [InlineData("aftab-studio.ir", "aftab-studio.ir")]
    [InlineData("HTTPS://www.Aftab-Studio.ir/", "aftab-studio.ir")]
    [InlineData("http://aftab-studio.ir:80", "aftab-studio.ir")]
    public void Variants_of_one_address_are_equal(string value, string expected)
        => Assert.Equal(expected, WebsiteHost.Normalize(value));

    private static readonly TenantAddressRules.Row[] Studios =
    [
        new(1, "panel.aftab.ir", "aftab.ir"),
        new(2, "panel.two.ir", "-"),
        new(3, "panel.three.ir", ""),
    ];

    [Theory]
    [InlineData("two.ir", 2, null)]                                       // free
    [InlineData("-", 2, null)]                                            // none
    [InlineData("https://www.AFTAB.ir/", 1, null)]                        // own address, unchanged
    [InlineData("https://www.AFTAB.ir/", 2, ErrorType.Conflict)]          // another studio's booking website
    [InlineData("panel.three.ir", 2, ErrorType.Conflict)]                 // any studio's panel domain
    [InlineData("panel.two.ir", 2, ErrorType.Conflict)]                   // own panel domain
    [InlineData("http://", 2, ErrorType.Validation)]                      // unusable
    public void Booking_rules(string booking, int selfId, ErrorType? expected)
        => Assert.Equal(expected, TenantAddressRules.CheckBooking(booking, selfId, Studios)?.ErrorType);

    [Theory]
    [InlineData(null, true)]
    [InlineData("-", true)]
    [InlineData("https://aftab.ir/about", true)] // may be anybody's: it identifies nothing
    [InlineData("panel.two.ir", true)]
    [InlineData("http://", false)]
    public void A_studios_own_website_only_has_to_be_an_address(string? website, bool isFine)
        => Assert.Equal(isFine, TenantAddressRules.CheckWebsite(website) is null);

    [Theory]
    [InlineData("new.ir", null)]
    [InlineData("WWW.aftab.ir", ErrorType.Conflict)] // a studio's booking website cannot become a panel domain
    public void Domain_rules(string domain, ErrorType? expected)
        => Assert.Equal(expected, TenantAddressRules.CheckDomain(domain, Studios)?.ErrorType);
}

public class BookingOwnersTests
{
    [Fact]
    public void A_shared_address_serves_nobody_and_missing_websites_are_not_listed()
    {
        var owners = TenantAddressRules.BookingOwners(
        [
            new(1, "p1.ir", "dup.ir"),
            new(2, "p2.ir", "https://www.DUP.ir/"),      // same address, written differently
            new(3, "p3.ir", "own.ir"),
            new(4, "p4.ir", "-"),
            new(5, "p5.ir", ""),
            new(6, "p6.ir", "http://"),                  // unusable
        ]);

        Assert.Equal(2, owners.Count);
        Assert.Null(owners["dup.ir"]);
        Assert.Equal(3, owners["own.ir"]);
        Assert.Equal(3, owners["OWN.ir"]);
    }
}

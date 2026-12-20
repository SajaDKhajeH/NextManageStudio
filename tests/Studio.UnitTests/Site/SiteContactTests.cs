using Studio.Application.Features.Site.Public;

namespace Studio.UnitTests.Site;

public class SiteContactTests
{
    [Theory]
    [InlineData(" 02112345678 ", "09120000000", "02112345678")]
    [InlineData("", "09120000000", "09120000000")]
    [InlineData(null, " 09120000000 ", "09120000000")]
    [InlineData(" ", null, "")]
    [InlineData(null, null, "")]
    public void The_help_dialog_shows_the_office_phone_else_the_mobile(string tel, string mobile, string expected)
        => Assert.Equal(expected, SiteCatalog.ContactPhone(tel, mobile));

    [Theory]
    [InlineData("aftab.studio", "aftab.studio")]
    [InlineData(" @aftab_studio ", "aftab_studio")]
    [InlineData("https://www.instagram.com/aftab.studio/", "aftab.studio")]
    [InlineData("instagram.com/aftab.studio", "aftab.studio")]
    [InlineData("", "")]
    [InlineData(null, "")]
    [InlineData("https://evil.example/x", "")]
    [InlineData("a b", "")]
    [InlineData("<script>", "")]
    [InlineData("javascript:alert(1)", "")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "")]
    public void Only_a_plain_instagram_handle_reaches_the_site(string raw, string expected)
        => Assert.Equal(expected, SiteCatalog.InstagramHandle(raw));
}

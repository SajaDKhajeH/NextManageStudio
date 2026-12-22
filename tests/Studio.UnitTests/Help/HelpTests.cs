using Studio.Application.Features.Help;

namespace Studio.UnitTests.Help;

public class HelpSanitizerTests
{
    [Theory]
    [InlineData("<script>alert(1)</script>سلام", "سلام")]
    [InlineData("<p onclick=\"x()\">متن</p>", "<p>متن</p>")]
    [InlineData("<a href=\"javascript:alert(1)\">لینک</a>", "<a>لینک</a>")]
    [InlineData("<img src=x onerror=alert(1)>", "")]
    [InlineData("<iframe src=\"https://evil\"></iframe>پس", "پس")]
    [InlineData("a < b > c & d", "a &lt; b &gt; c &amp; d")]
    [InlineData("<style>body{}</style>x", "x")]
    public void Dangerous_markup_is_removed(string input, string expected)
        => Assert.Equal(expected, HelpSanitizer.Sanitize(input));

    [Fact]
    public void Safe_link_and_page_link_are_kept()
    {
        Assert.Equal("<a href=\"https://example.com/a?b=1&amp;c=2\" rel=\"noopener\">x</a>", HelpSanitizer.Sanitize("<a href=\"https://example.com/a?b=1&c=2\">x</a>"));
        Assert.Equal("<a href=\"Settings.aspx?help=services\" rel=\"noopener\">x</a>", HelpSanitizer.Sanitize("<a href=\"Settings.aspx?help=services\">x</a>"));
    }

    [Fact]
    public void Show_me_link_to_a_page_target_is_kept()
        => Assert.Equal("<a href=\"#show-save-button\">ذخیره</a>", HelpSanitizer.Sanitize("<a href=\"#show-save-button\">ذخیره</a>"));

    [Fact]
    public void Image_is_kept_only_with_a_guid_key()
    {
        var g = Guid.NewGuid();
        Assert.Equal($"<img data-help-img=\"{g:D}\" alt=\"\">", HelpSanitizer.Sanitize($"<img data-help-img=\"{g}\" src=\"http://x\">"));
        Assert.Equal("", HelpSanitizer.Sanitize("<img data-help-img=\"../../x\">"));
    }

    [Fact]
    public void Allowed_formatting_and_existing_entities_survive()
        => Assert.Equal("<ul><li><strong>الف</strong> &nbsp;ب</li></ul>", HelpSanitizer.Sanitize("<ul><li><STRONG class=\"x\">الف</STRONG> &nbsp;ب</li></ul>"));
}

public class HelpRulesTests
{
    [Fact]
    public void Normalize_sanitizes_html_and_strips_tags_from_plain_fields()
    {
        var c = new HelpContent
        {
            Summary = "<b>خلاصه</b>",
            Sections = [new HelpSection { Key = "intro", Title = "عنوان<script>x</script>", Html = "<p>ok</p><script>x</script>" }],
            Steps = [new HelpTourStep { Target = "save-button", Title = "ذخیره", Html = "<i onclick=1>متن</i>" }]
        };
        var (clean, error) = HelpRules.Normalize(c);
        Assert.Null(error);
        Assert.Equal("خلاصه", clean.Summary);
        Assert.Equal("<p>ok</p>", clean.Sections[0].Html);
        Assert.Equal("<i>متن</i>", clean.Steps[0].Html);
    }

    [Theory]
    [InlineData("a b")]
    [InlineData("x\"y")]
    public void Normalize_rejects_bad_target(string target)
    {
        var (_, error) = HelpRules.Normalize(new HelpContent { Steps = [new HelpTourStep { Target = target }] });
        Assert.NotNull(error);
    }

    [Fact]
    public void Normalize_rejects_callout_outside_image_and_bad_image_key()
    {
        Assert.NotNull(HelpRules.Normalize(new HelpContent { Steps = [new HelpTourStep { Callouts = [new HelpCallout { N = 1, X = 120, Y = 5 }] }] }).Error);
        Assert.NotNull(HelpRules.Normalize(new HelpContent { Steps = [new HelpTourStep { ImageKey = "not-a-guid" }] }).Error);
    }

    [Theory]
    [InlineData("manageproject", true)]
    [InlineData("Manage", false)]
    [InlineData("a/b", false)]
    [InlineData("", false)]
    public void Page_key_pattern(string key, bool ok) => Assert.Equal(ok, HelpRules.PageKeyPattern.IsMatch(key));

    [Fact]
    public void Image_type_comes_from_bytes_not_name()
    {
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 };
        var jpg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 };
        var html = System.Text.Encoding.ASCII.GetBytes("<html><script>alert(1)</script></html>");
        Assert.Equal("image/png", UploadHelpImageCommandHandler.Sniff(png));
        Assert.Equal("image/jpeg", UploadHelpImageCommandHandler.Sniff(jpg));
        Assert.Null(UploadHelpImageCommandHandler.Sniff(html));
    }

    [Fact]
    public void Content_round_trips_through_json()
    {
        var c = new HelpContent { Summary = "فارسی", Steps = [new HelpTourStep { Target = "t", Title = "عنوان" }] };
        var back = HelpContentSerializer.Deserialize(HelpContentSerializer.Serialize(c));
        Assert.Equal("فارسی", back.Summary);
        Assert.Equal("t", back.Steps[0].Target);
    }
}
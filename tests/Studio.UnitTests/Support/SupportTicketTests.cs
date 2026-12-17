using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Application.Features.SupportTickets;
using Studio.Domain.Enums;
using Studio.Infrastructure.Services.Support;

namespace Studio.UnitTests.Support;

public class SupportTicketTests
{
    [Theory]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, "image/png")]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "image/jpeg")]
    [InlineData(new byte[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0, (byte)'W', (byte)'E', (byte)'B', (byte)'P' }, "image/webp")]
    [InlineData(new byte[] { (byte)'<', (byte)'s', (byte)'v', (byte)'g', (byte)'>' }, null)]
    [InlineData(new byte[] { }, null)]
    public void Image_type_comes_from_the_content(byte[] bytes, string expected)
        => Assert.Equal(expected, SupportTicketRules.ImageContentType(bytes));

    [Theory]
    [InlineData("https://studio.example/r.aspx?invoice=1#x", "/r.aspx")]
    [InlineData("/Invoice/Get/3f2504e0-4f89-11d3-9a0c-0305e82c3301", "/Invoice/Get/[id]")]
    [InlineData("/Family/GetFamily?mobile=09121234567", "/Family/GetFamily")]
    [InlineData(null, null)]
    public void Only_the_path_of_an_address_is_kept(string url, string expected)
        => Assert.Equal(expected, SupportTicketRules.CleanPath(url));

    [Fact]
    public void Context_keeps_known_fields_only_and_redacts_secrets()
    {
        var json = """
            {"token":"secret","apiErrors":[{"route":"/a?x=1","status":500,"traceId":"0HN1:00000002",
              "message":"Bearer eyJabc.def.ghi for ۰۹۱۲۱۲۳۴۵۶۷","body":"secret"}],"jsErrors":null}
            """;

        var clean = SupportTicketRules.SanitizeContext(json);

        Assert.DoesNotContain("secret", clean);
        Assert.DoesNotContain("eyJabc", clean);
        Assert.DoesNotContain("۰۹۱۲۱۲۳۴۵۶۷", clean);
        Assert.Contains("0HN1:00000002", clean);
        Assert.Contains("\"route\":\"/a\"", clean);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("{}")]
    public void Unreadable_or_empty_context_is_dropped(string json)
        => Assert.Null(SupportTicketRules.SanitizeContext(json));

    [Fact]
    public void Context_is_limited_to_the_latest_items()
    {
        var items = string.Join(",", Enumerable.Range(1, 30).Select(i => $$"""{"message":"m{{i}}"}"""));

        var clean = SupportTicketRules.SanitizeContext($$"""{"jsErrors":[{{items}}]}""");

        Assert.DoesNotContain("\"m20\"", clean);
        Assert.Contains("\"m30\"", clean);
    }

    [Theory]
    [InlineData("-1001234567890", true)]
    [InlineData("@studio_support", true)]
    [InlineData("12345", true)]
    [InlineData("@x", false)]
    [InlineData("a b", false)]
    [InlineData("https://t.me/x", false)]
    public void Chat_ids_are_checked(string value, bool valid)
        => Assert.Equal(valid, SupportChatId.IsValid(value));

    private sealed class Monitor(SupportTicketOptions value) : IOptionsMonitor<SupportTicketOptions>
    {
        public SupportTicketOptions CurrentValue => value;
        public SupportTicketOptions Get(string name) => value;
        public IDisposable OnChange(Action<SupportTicketOptions, string> listener) => null;
    }

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler, IHttpClientFactory
    {
        public List<string> Urls { get; } = [];
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Urls.Add(request.RequestUri.AbsoluteUri);
            return Task.FromResult(respond(request));
        }
    }

    private static HttpResponseMessage Reply(string json) => new(System.Net.HttpStatusCode.OK) { Content = new StringContent(json) };

    private static SupportTicketOptions WithTokens()
    {
        var options = new SupportTicketOptions();
        options.Telegram.Token = "111:aaa";
        options.Eitaa.Token = "bot222:bbb";
        return options;
    }

    [Fact]
    public async Task Each_channel_calls_its_own_address()
    {
        var http = new Handler(_ => Reply("""{"ok":true}"""));
        var options = new Monitor(WithTokens());

        Assert.Null(await new TelegramSupportNotifier(http, options, NullLogger<TelegramSupportNotifier>.Instance)
            .SendAsync("1", "x", default));
        Assert.Null(await new EitaaSupportNotifier(http, options, NullLogger<EitaaSupportNotifier>.Instance)
            .SendAsync("1", "x", default));

        Assert.Equal(["https://api.telegram.org/bot111:aaa/sendMessage", "https://eitaayar.ir/api/bot222:bbb/sendMessage"], http.Urls);
    }

    [Fact]
    public async Task A_failure_never_reports_the_token()
    {
        var options = new Monitor(WithTokens());
        var refused = new Handler(_ => Reply("""{"ok":false,"description":"bad token 111:aaa"}"""));
        var down = new Handler(r => throw new HttpRequestException("cannot reach " + r.RequestUri));

        foreach (var http in new[] { refused, down })
        {
            var error = await new TelegramSupportNotifier(http, options, NullLogger<TelegramSupportNotifier>.Instance)
                .SendAsync("1", "x", default);
            Assert.NotNull(error);
            Assert.DoesNotContain("111:aaa", error);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("../x")]
    public async Task Without_a_usable_token_nothing_is_sent(string token)
    {
        var options = new SupportTicketOptions();
        options.Eitaa.Token = token;
        var http = new Handler(_ => Reply("""{"ok":true}"""));
        var notifier = new EitaaSupportNotifier(http, new Monitor(options), NullLogger<EitaaSupportNotifier>.Instance);

        Assert.False(notifier.IsConfigured);
        Assert.NotNull(await notifier.SendAsync("1", "x", default));
        Assert.Empty(http.Urls);
    }

    [Fact]
    public void The_notice_carries_no_description()
        => Assert.Equal("گزارش خطای جدید (Production)\nکد: ER-7\nآتلیه: الف\nشدت: ظاهری\nصفحه: -",
            SupportTicketRules.NoticeText("Production", 7, "الف", SupportSeverity.Cosmetic, null));
}

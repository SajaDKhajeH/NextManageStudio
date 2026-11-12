using Microsoft.Extensions.Logging.Abstractions;
using Studio.Domain.Models;
using Studio.Domain.Repositories;
using Studio.Infrastructure.Services.Sms;
using System.Net;
using System.Text;

namespace Studio.UnitTests.Security;

/// <summary>SEC-I03: the SMS adapter posts a form body (no secrets in a query string) and keeps the text intact.</summary>
public class KavenegarSmsSenderTests
{
    private sealed class Settings : ISettingRepo
    {
        public Task<Dictionary<string, string>> GetSettingsAsync(int tenantId, string[] key, CancellationToken ct)
            => Task.FromResult(new Dictionary<string, string> { ["KavenegarApiKey"] = "SECRET/KEY", ["KavenegarSender"] = "10004346" });
        public Task<string> GetSettingAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> GetBaseUrlAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> HasSmsConfigAsync(int tenantId, CancellationToken ct) => throw new NotSupportedException();
        public Task<TenantUiConfig> GetUiConfigAsync(int tenantId, CancellationToken ct) => throw new NotSupportedException();
        public Task SaveUiConfigAsync(int tenantId, TenantUiConfig config, CancellationToken ct) => throw new NotSupportedException();
        public Task<T> GetJsonSettingAsync<T>(string key, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class Capture(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request;
        public string? Form;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Request = request;
            Form = request.Content == null ? null : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false) { BaseAddress = KavenegarSmsSender.BaseAddress };
    }

    private const string Ok = """{"return":{"status":200,"message":"تایید شد"},"entries":[{"messageid":8792343,"cost":120}]}""";

    private static (KavenegarSmsSender Sender, Capture Handler) Create(HttpStatusCode status = HttpStatusCode.OK, string body = Ok)
    {
        var handler = new Capture(status, body);
        return (new KavenegarSmsSender(new Factory(handler), new Settings(), NullLogger<KavenegarSmsSender>.Instance), handler);
    }

    [Fact]
    public async Task Sends_a_form_post_without_a_query_string()
    {
        var (sender, handler) = Create();

        var result = await sender.SendSmsAsync(1, "09132391801", "کد: 123456", default);

        Assert.True(result.Success, result.Message);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("", handler.Request.RequestUri!.Query);
        Assert.Equal("/v1/SECRET%2FKEY/sms/send.json", handler.Request.RequestUri.AbsolutePath);
        Assert.Equal(8792343L.ToString(), result.Data.MessageId);
    }

    [Fact]
    public async Task Special_characters_survive_intact()
    {
        var (sender, handler) = Create();
        const string text = "Tom & Jerry #1 + \"quoted\" <b>";

        await sender.SendSmsAsync(1, "09132391801", text, default);

        var form = System.Web.HttpUtility.ParseQueryString(handler.Form!);
        Assert.Equal(text, form["message"]);
        Assert.Equal("09132391801", form["receptor"]);
        Assert.Equal("10004346", form["sender"]);
    }

    [Fact]
    public async Task Provider_error_text_is_returned_but_http_details_are_not()
    {
        var (sender, _) = Create(HttpStatusCode.OK, """{"return":{"status":418,"message":"اعتبار کافی نیست"},"entries":null}""");
        var providerError = await sender.SendSmsAsync(1, "09132391801", "x", default);
        Assert.False(providerError.Success);
        Assert.Equal("اعتبار کافی نیست", providerError.Message);

        var (sender2, _) = Create(HttpStatusCode.InternalServerError, "<html>stack trace…</html>");
        var httpError = await sender2.SendSmsAsync(1, "09132391801", "x", default);
        Assert.False(httpError.Success);
        Assert.DoesNotContain("stack", httpError.Message);
        Assert.DoesNotContain("500", httpError.Message);
    }

    [Theory]
    [InlineData("09132391801", "0912****567")]
    [InlineData("123", "***")]
    [InlineData(null, "***")]
    public void Phone_numbers_are_masked_in_logs(string? mobile, string expected)
        => Assert.Equal(expected, KavenegarSmsSender.MaskMobile(mobile!));
}

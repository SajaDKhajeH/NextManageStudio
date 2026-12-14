using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Polly;
using Polly.CircuitBreaker;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Repositories;
using Studio.Shared.Constants;
using System.Text.Json.Serialization;

namespace Studio.Infrastructure.Services.Sms;

/// <summary>
/// Kavenegar SMS adapter (SEC-I03):
/// <list type="bullet">
/// <item>POST with a form body — the API key, recipient and text (incl. OTP codes) are never in a query string, and the
/// named client has its HTTP request loggers removed, so none of them can end up in logs.</item>
/// <item>The text is form-encoded (the old <c>HtmlEncode</c> broke messages containing <c>&amp;</c>, <c>#</c>, <c>+</c>).</item>
/// <item>A failure is <see cref="ErrorType.OutcomeUnknown"/> when the request may have reached the provider and no answer
/// says what happened (timeout, broken connection, unreadable reply); callers must not resend those automatically.</item>
/// <item>Phone numbers are masked in logs; exception and HTTP details are logged, not returned to callers.</item>
/// </list>
/// </summary>
internal sealed class KavenegarSmsSender(
    IHttpClientFactory httpClientFactory,
    ISettingRepo settingRepo,
    ILogger<KavenegarSmsSender> logger) : ISmsSender
{
    /// <summary>Named client registered with a base address, a timeout and no request logging.</summary>
    public const string HttpClientName = "Kavenegar";
    public static readonly Uri BaseAddress = new("https://api.kavenegar.com/");

    private const string GenericFailure = "ارسال پیامک ناموفق بود. لطفاً بعداً دوباره تلاش کنید.";

    /// <summary>One breaker for the process (network failures are not per tenant): 2 failures open it for 3 seconds.</summary>
    private static readonly AsyncCircuitBreakerPolicy CircuitBreaker =
        Policy.Handle<HttpRequestException>().Or<TaskCanceledException>().CircuitBreakerAsync(2, TimeSpan.FromSeconds(3));

    public async Task<Result<SendSmsResult>> SendSmsAsync(int tenantId, string receiver, string text, CancellationToken ct)
    {
        var requested = false; // true once the message may have left this process
        try
        {
            var settings = await settingRepo.GetSettingsAsync(
                tenantId, [SettingKeys.KavenegarApiKey, SettingKeys.KavenegarSender], ct);
            settings.TryGetValue(SettingKeys.KavenegarApiKey, out var apiKey);
            settings.TryGetValue(SettingKeys.KavenegarSender, out var sender);

            if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(sender))
                return Result<SendSmsResult>.Failed("سامانه پیامکی برای شما راه اندازی نشده!");

            var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await CircuitBreaker.ExecuteAsync(async token =>
            {
                using var body = new FormUrlEncodedContent(
                [
                    new KeyValuePair<string, string>("receptor", receiver ?? ""),
                    new KeyValuePair<string, string>("sender", sender),
                    new KeyValuePair<string, string>("message", text ?? "")
                ]);
                requested = true;
                // The key is a path segment of Kavenegar's API; escape it so it cannot alter the path.
                return await client.PostAsync($"v1/{Uri.EscapeDataString(apiKey)}/sms/send.json", body, token);
            }, ct);

            var content = await response.Content.ReadAsStringAsync(ct) ?? "";
            var result = TryParse(content);

            if (response.IsSuccessStatusCode && result?.Return?.status == 200 && result.entries?.Length > 0)
            {
                return Result<SendSmsResult>.Ok(new SendSmsResult
                {
                    Cost = result.entries[0].cost,
                    MessageId = result.entries[0].messageid.ToString(),
                });
            }

            logger.LogError(
                "Kavenegar send failed for tenant {TenantId} to {Receiver}: HTTP {StatusCode}, provider status {ProviderStatus} {ProviderMessage}",
                tenantId, MaskMobile(receiver), (int)response.StatusCode, result?.Return?.status, result?.Return?.message);

            // Only a readable non-200 provider status is a definite refusal.
            var refused = result?.Return is { status: not 0 and not 200 };
            // The provider's status text (e.g. insufficient credit) is actionable for staff and contains no secret.
            return Result<SendSmsResult>.Failed(
                refused ? ErrorType.Failure : ErrorType.OutcomeUnknown,
                string.IsNullOrWhiteSpace(result?.Return?.message) ? GenericFailure : result.Return.message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Kavenegar send failed for tenant {TenantId} to {Receiver}", tenantId, MaskMobile(receiver));
            return Result<SendSmsResult>.Failed(
                requested && !NeverSent(ex) ? ErrorType.OutcomeUnknown : ErrorType.Failure, GenericFailure);
        }
    }

    /// <summary>Failures that happen before the request is written: an open circuit or no connection.</summary>
    private static bool NeverSent(Exception ex) => ex is BrokenCircuitException
        || ex is HttpRequestException
        {
            HttpRequestError: HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError
                or HttpRequestError.SecureConnectionError or HttpRequestError.ProxyTunnelError
        };

    public Task<Result<SendSmsResult>> SendSmsOTPAsync(int tenantId, string receiver, string text, CancellationToken ct)
        => SendSmsAsync(tenantId, receiver, text, ct);

    /// <summary><c>0912****567</c> — enough to tell numbers apart in logs without storing them.</summary>
    internal static string MaskMobile(string mobile)
        => string.IsNullOrEmpty(mobile) || mobile.Length < 8
            ? "***"
            : mobile[..4] + new string('*', mobile.Length - 7) + mobile[^3..];

    private static RootObject? TryParse(string content)
    {
        try { return JsonConvert.DeserializeObject<RootObject>(content); }
        catch (JsonException) { return null; }
    }

    public class RootObject
    {
        [JsonPropertyName("return")]
        [JsonProperty("return")]
        public Return? Return { get; set; }
        public Entries[]? entries { get; set; }
    }

    public class Return
    {
        public int status { get; set; }
        public string? message { get; set; }
    }

    public class Entries
    {
        public long messageid { get; set; }
        public string? message { get; set; }
        public int status { get; set; }
        public string? statustext { get; set; }
        public string? sender { get; set; }
        public string? receptor { get; set; }
        public long date { get; set; }
        public int cost { get; set; }
    }
}

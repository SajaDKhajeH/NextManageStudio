using System.Text.Json.Serialization;
using Polly;
using Polly.CircuitBreaker;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Repositories;
using Studio.Shared.Constants;
using System.Web;
using Newtonsoft.Json;
using Serilog;

namespace Studio.Infrastructure.Services.Sms;

internal class KavenegarSmsSender : ISmsSender
{
    private static AsyncCircuitBreakerPolicy _circuitBreakerPolicy;
    ISettingRepo _settingRepo;
    private readonly HttpClient _httpClient;
    private const string url = "https://api.kavenegar.com/";
    private ILogger _logger;

    public KavenegarSmsSender(IHttpClientFactory httpClientFactory, ISettingRepo settingRepo, ILogger logger)
    {
        _logger = logger;
        _settingRepo = settingRepo;
        _circuitBreakerPolicy = Policy.Handle<Exception>()
            .CircuitBreakerAsync(2, TimeSpan.FromSeconds(3));

        var _retryPolicy = Policy<Result>.Handle<Exception>().RetryAsync(2);

        var _fallbackPolicy = Policy<Result>.Handle<Exception>().FallbackAsync
            (Result.Failed("Error on Sending message"));

        _httpClient = httpClientFactory.CreateClient();
        _httpClient.BaseAddress = new Uri(url);
    }

    public async Task<Result<SendSmsResult>> SendSmsAsync(
        int tenantId,
        string receiver,
        string text,
        CancellationToken ct)
    {
        try
        {
            string[] settingKeys =
            [
                SettingKeys.KavenegarApiKey,
                SettingKeys.KavenegarSender
            ];
            var settings = await _settingRepo.GetSettingsAsync(tenantId, settingKeys, ct);

            if (!settings.TryGetValue(SettingKeys.KavenegarApiKey, out var apiKey))
            {
                apiKey = null;
            }

            if (!settings.TryGetValue(SettingKeys.KavenegarSender, out var sender))
            {
                sender = null;
            }

            if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(sender))
            {
                return Result<SendSmsResult>.Failed("سامانه پیامکی برای شما راه اندازی نشده!");
            }

            text = HttpUtility.HtmlEncode(text);
            var response = await _circuitBreakerPolicy.ExecuteAsync(async () =>
            {
                // var content = new FormUrlEncodedContent
                // (
                //     new[]
                //     {
                //         new KeyValuePair<string, string>("receiver",receiver),
                //         new KeyValuePair<string, string>("text",text)
                //     }
                // );
                var req = $"v1/{apiKey}/sms/send.json?receptor={receiver}&sender={sender}&message={text}";
                return await _httpClient.GetAsync(req); //, content
            });
            var content = await response.Content.ReadAsStringAsync() ?? "";
            if (!response.IsSuccessStatusCode)
            {
                return Result<SendSmsResult>.Failed(response.StatusCode + content);
            }

            var result = JsonConvert.DeserializeObject<RootObject>(content);
            if (result?.Return.status == 200)
            {
                return Result<SendSmsResult>.Ok(new SendSmsResult
                {
                    Cost = result.entries.First().cost,
                    MessageId = result.entries.First().messageid.ToString(),
                });
            }
            _logger.Error(JsonConvert.SerializeObject(result), "Error on Sending message for {receiver}", receiver);
            return Result<SendSmsResult>.Failed(result?.Return.message);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error on Sending message for {receiver}", receiver);
            return Result<SendSmsResult>.Failed(ex.Message);
        }
    }

    public async Task<Result<SendSmsResult>> SendSmsOTPAsync(int tenantId, string receiver, string text, CancellationToken ct)
    {
        return await SendSmsAsync(tenantId, receiver, text, ct);
    }

    public class RootObject
    {
        [JsonPropertyName("return")]
        [JsonProperty("return")]
        public Return Return { get; set; }
        public Entries[] entries { get; set; }
    }

    public class Return
    {
        public int status { get; set; }
        public string message { get; set; }
    }

    public class Entries
    {
        public int messageid { get; set; }
        public string message { get; set; }
        public int status { get; set; }
        public string statustext { get; set; }
        public string sender { get; set; }
        public string receptor { get; set; }
        public int date { get; set; }
        public int cost { get; set; }
    }
}
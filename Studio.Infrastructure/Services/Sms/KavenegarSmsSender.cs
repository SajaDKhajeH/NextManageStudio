using Polly;
using Polly.CircuitBreaker;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Repositories;
using Studio.Shared.Constants;
using System.Web;

namespace Studio.Infrastructure.Services.Sms;

internal class KavenegarSmsSender : ISmsSender
{
    private static AsyncCircuitBreakerPolicy _circuitBreakerPolicy;
    ISettingRepo _settingRepo;
    private readonly HttpClient _httpClient;
    private const string url = "https://api.kavenegar.com/";

    public KavenegarSmsSender(IHttpClientFactory httpClientFactory, ISettingRepo settingRepo)
    {
        _settingRepo = settingRepo;
        _circuitBreakerPolicy = Policy.Handle<Exception>()
                               .CircuitBreakerAsync(2, TimeSpan.FromSeconds(3));

        var _retryPolicy = Policy<Result>.Handle<Exception>().RetryAsync(2);

        var _fallbackPolicy = Policy<Result>.Handle<Exception>().FallbackAsync
            (Result.Failed("Error on Sending message"));

        _httpClient = httpClientFactory.CreateClient();
        _httpClient.BaseAddress = new Uri(url);
    }

    public async Task<Result<SendSmsResult>> SendSmsAsync(string receiver, string text, CancellationToken cancellationToken)
    {
        string[] settingKeys =
            [
                SettingKeys.KavenegarApiKey,
                SettingKeys.KavenegarSender
            ];
        var settings = await _settingRepo.GetSettingsAsync(settingKeys, cancellationToken);

        if (!settings.TryGetValue(SettingKeys.KavenegarApiKey, out string? apiKey))
        {
            apiKey = null;
        }
        if (!settings.TryGetValue(SettingKeys.KavenegarSender, out string? sender))
        {
            sender = null;
        }
        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(sender))
        {
            return Result<SendSmsResult>.Failed("سامانه پیامکی برای شما راه اندازی نشده!");
        }

        text = HttpUtility.HtmlEncode(text);
        var result = await _circuitBreakerPolicy.ExecuteAsync(async () =>
        {
            var content = new FormUrlEncodedContent
            (
                new[]
                {
                    new KeyValuePair<string, string>("receiver",receiver),
                    new KeyValuePair<string, string>("text",text)
                }
            );
            string req = $"v1/{apiKey}/sms/send.json?receptor={receiver}&sender={sender}&message={text}";
            return await _httpClient.PostAsync(req, content);
        });
        string content = (await result.Content.ReadAsStringAsync()) ?? "";
        if (!result.IsSuccessStatusCode)
        {
            return Result<SendSmsResult>.Failed(result.StatusCode.ToString() + content);
        }
        Random rnd = new Random();
        return Result<SendSmsResult>.Ok(new SendSmsResult
        {
            Cost = rnd.Next(1000, 5000),
            MessageId = Guid.NewGuid().ToString(),
        });
    }
}

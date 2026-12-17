using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.SupportTickets;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Services.Support;

/// <summary>
/// Telegram and Eitaayar take the same call: <c>POST {base}/{prefix}{token}/sendMessage</c> with <c>chat_id</c> and
/// <c>text</c>. The token is part of the address, so neither the address nor an exception is ever logged. Options are
/// read on every send: a token set later in configuration works without a restart.
/// </summary>
public abstract class SupportBotNotifier(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<SupportTicketOptions> options,
    ILogger logger) : ISupportNotifier
{
    public const string HttpClientName = "SupportBot";

    public abstract SupportNotificationChannel Channel { get; }
    protected abstract string PathPrefix { get; }
    protected abstract SupportBotOptions Bot(SupportTicketOptions value);

    public bool IsConfigured => IsValidToken(Bot(options.CurrentValue)?.Token);

    private static bool IsValidToken(string token)
        => !string.IsNullOrWhiteSpace(token) && token.All(c => char.IsAsciiLetterOrDigit(c) || c is ':' or '_' or '-');

    public async Task<string> SendAsync(string chatId, string text, CancellationToken ct)
    {
        var bot = Bot(options.CurrentValue);
        if (!IsValidToken(bot?.Token))
            return "توکن در تنظیمات سرور نیست یا نامعتبر است";
        if (!Uri.TryCreate(bot.BaseUrl?.TrimEnd('/') + "/", UriKind.Absolute, out var baseUri) || baseUri.Scheme != Uri.UriSchemeHttps)
            return "نشانی سرویس در تنظیمات سرور نامعتبر است";

        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var body = new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("chat_id", chatId ?? ""),
                new KeyValuePair<string, string>("text", text)
            ]);
            // Concatenated, not Uri-combined: the ":" in a token would be read as a URI scheme.
            using var response = await client.PostAsync(new Uri($"{baseUri.AbsoluteUri.TrimEnd('/')}/{PathPrefix}{bot.Token}/sendMessage"), body, ct);
            var reply = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
            if (response.IsSuccessStatusCode && reply.ValueKind == JsonValueKind.Object
                && reply.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True)
                return null;

            var description = reply.ValueKind == JsonValueKind.Object && reply.TryGetProperty("description", out var d)
                ? d.ToString().Replace(bot.Token, "***")
                : null;
            logger.LogWarning("{Channel} refused a support notice: HTTP {StatusCode} {Description}",
                Channel, (int)response.StatusCode, description);
            return $"HTTP {(int)response.StatusCode} {description}".Trim();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning("{Channel} could not be reached for a support notice: {Error}", Channel, ex.GetType().Name);
            return ex is JsonException ? "پاسخ سرویس قابل خواندن نبود" : "سرویس در دسترس نیست";
        }
    }
}

public sealed class TelegramSupportNotifier(IHttpClientFactory factory, IOptionsMonitor<SupportTicketOptions> options,
    ILogger<TelegramSupportNotifier> logger) : SupportBotNotifier(factory, options, logger)
{
    public override SupportNotificationChannel Channel => SupportNotificationChannel.Telegram;
    protected override string PathPrefix => "bot";
    protected override SupportBotOptions Bot(SupportTicketOptions value) => value.Telegram;
}

public sealed class EitaaSupportNotifier(IHttpClientFactory factory, IOptionsMonitor<SupportTicketOptions> options,
    ILogger<EitaaSupportNotifier> logger) : SupportBotNotifier(factory, options, logger)
{
    public override SupportNotificationChannel Channel => SupportNotificationChannel.Eitaa;
    protected override string PathPrefix => "api/";
    protected override SupportBotOptions Bot(SupportTicketOptions value) => value.Eitaa;
}

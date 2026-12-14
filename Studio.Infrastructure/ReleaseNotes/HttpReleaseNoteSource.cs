using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Features.ReleaseNotes.Sync;

namespace Studio.Infrastructure.ReleaseNotes;

/// <summary>Reads the release notes of the master environment (stage) through its export endpoint.</summary>
public sealed class HttpReleaseNoteSource(IHttpClientFactory httpClientFactory, IOptions<ReleaseNoteSyncOptions> options,
    ILogger<HttpReleaseNoteSource> logger) : IReleaseNoteSource
{
    public const string HttpClientName = "release-note-source";

    public async Task<Result<List<ReleaseNoteSyncItem>>> FetchAsync(CancellationToken ct)
    {
        var settings = options.Value;
        // The key travels in a header: never over plain http (loopback excepted, for local development).
        if (!Uri.TryCreate(settings.Source?.BaseUrl?.Trim().TrimEnd('/') + "/ReleaseNote/Export", UriKind.Absolute, out var url)
            || (url.Scheme != Uri.UriSchemeHttps && !url.IsLoopback))
            return Result<List<ReleaseNoteSyncItem>>.Failed("آدرس منبع به‌روزرسانی‌ها معتبر نیست (باید https باشد)");
        if ((settings.SyncKey?.Length ?? 0) < ReleaseNoteSyncOptions.MinKeyLength)
            return Result<List<ReleaseNoteSyncItem>>.Failed("کلید همگام‌سازی به‌روزرسانی‌ها تنظیم نشده است");

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add(ReleaseNoteSyncOptions.KeyHeaderName, settings.SyncKey);
            using var response = await httpClientFactory.CreateClient(HttpClientName).SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Release note source answered {Status}", (int)response.StatusCode);
                return Result<List<ReleaseNoteSyncItem>>.Failed($"منبع به‌روزرسانی‌ها پاسخ نداد ({(int)response.StatusCode})");
            }

            var body = await response.Content.ReadFromJsonAsync<Result<List<ReleaseNoteSyncItem>>>(ct);
            return body is { Success: true, Data: not null }
                ? Result<List<ReleaseNoteSyncItem>>.Ok(body.Data)
                : Result<List<ReleaseNoteSyncItem>>.Failed("پاسخ منبع به‌روزرسانی‌ها معتبر نیست");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException
                                       && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Release note source could not be read");
            return Result<List<ReleaseNoteSyncItem>>.Failed("اتصال به منبع به‌روزرسانی‌ها برقرار نشد");
        }
    }
}

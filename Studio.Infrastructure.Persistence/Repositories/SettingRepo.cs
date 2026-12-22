using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Domain.Entities;
using Studio.Domain.Models;
using Studio.Domain.Repositories;
using Studio.Shared.Constants;
using System.Text.Json;

namespace Studio.Infrastructure.Persistence.Repositories;

public class SettingRepo(IStudioUnitOfWork uow, IOptionsMonitor<SmsOptions> smsOptions) : ISettingRepo
{
    public async Task<string?> GetSettingAsync(string key, CancellationToken ct)
    {
        return await uow.Settings
            .Where(x => x.Key == key)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(ct);
    }
    public async Task<string?> GetBaseUrlAsync(CancellationToken ct)
    {
        var baseUrl = await uow.Settings
            .Where(x => x.Key == SettingKeys.FTPUrl)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(ct);

        if (string.IsNullOrEmpty(baseUrl))
            return null;

        return $"{baseUrl}/files/";
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="keys">cref="SettingKeys"</param>
    /// <param name="ct"></param>
    /// <returns></returns>
    public async Task<Dictionary<string, string>> GetSettingsAsync(int tenantId, string[] keys, CancellationToken ct)
    {
        var settings = await uow.Settings
             .IgnoreQueryFilters()
             .Where(x => x.TenantId == tenantId)
             .Where(x => keys.Contains(x.Key))
             .Select(x => new { x.Key, x.Value })
             .ToListAsync(ct);

        return settings.ToDictionary(x => x.Key, x => x.Value);
    }

    public async Task<bool> HasSmsConfigAsync(int tenantId, CancellationToken ct)
    {
        if (smsOptions.CurrentValue.RedirectToSupportChannel)
            return true; // SMS go to the support chat: the studio needs no Kavenegar account

        string[] settingKeys =
          [
                SettingKeys.KavenegarApiKey,
                SettingKeys.KavenegarSender
          ];
        var settings = await GetSettingsAsync(tenantId, settingKeys, ct);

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
            return false;
        }

        return true;
    }

    public async Task<TenantUiConfig> GetUiConfigAsync(int tenantId, CancellationToken ct)
    {
        var json = await uow.Settings
            .IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.UiConfig)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(ct);

        if (string.IsNullOrEmpty(json))
            return new TenantUiConfig { ProjectTabs = [.. ProjectTabs.All] };

        return JsonSerializer.Deserialize<TenantUiConfig>(json)
               ?? new TenantUiConfig { ProjectTabs = [.. ProjectTabs.All] };
    }

    public async Task SaveUiConfigAsync(int tenantId, TenantUiConfig config, CancellationToken ct)
    {
        var setting = await uow.Settings
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Key == SettingKeys.UiConfig, ct);

        var json = JsonSerializer.Serialize(config);

        if (setting is null)
        {
            uow.Settings.Add(new Setting
            {
                TenantId = tenantId,
                Key = SettingKeys.UiConfig,
                Value = json
            });
        }
        else
        {
            setting.Value = json;
        }

        await uow.SaveChangesAsync(ct);
    }

    public async Task<T?> GetJsonSettingAsync<T>(string key, CancellationToken ct)
    {
        string? json = await uow.Settings
          .Where(x => x.Key == key)
          .Select(x => x.Value)
          .SingleOrDefaultAsync(ct);

        if (string.IsNullOrEmpty(json))
        {
            return default(T);
        }
        JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };
        return JsonSerializer.Deserialize<T?>(json, JsonOptions);
    }
}
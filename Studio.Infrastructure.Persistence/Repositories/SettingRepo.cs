using Microsoft.EntityFrameworkCore;
using Studio.Application.Common;
using Studio.Domain.Repositories;
using Studio.Shared.Constants;

namespace Studio.Infrastructure.Persistence.Repositories;

public class SettingRepo(IStudioUnitOfWork uow) : ISettingRepo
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
}
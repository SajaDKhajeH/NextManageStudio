using Studio.Domain.Models;

namespace Studio.Domain.Repositories;

public interface ISettingRepo
{
    /// <summary>
    /// 
    /// </summary>
    /// <param name="key">SettingKeys</param>
    /// <param name="ct"></param>
    /// <returns></returns>
    Task<string> GetSettingAsync(string key, CancellationToken ct);
    Task<Dictionary<string, string>> GetSettingsAsync(int tenantId, string[] key, CancellationToken ct);
    Task<string> GetBaseUrlAsync(CancellationToken ct);
    Task<bool> HasSmsConfigAsync(int tenantId, CancellationToken ct);
    Task<TenantUiConfig> GetUiConfigAsync(int tenantId, CancellationToken ct);
    Task SaveUiConfigAsync(int tenantId, TenantUiConfig config, CancellationToken ct);
    Task<T> GetJsonSettingAsync<T>(string key, CancellationToken ct);
}
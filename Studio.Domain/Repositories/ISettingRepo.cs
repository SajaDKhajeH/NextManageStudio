namespace Studio.Domain.Repositories;

public interface ISettingRepo
{
    /// <summary>
    /// 
    /// </summary>
    /// <param name="key">SettingKeys</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<string> GetSettingAsync(string key, CancellationToken cancellationToken);
    Task<Dictionary<string, string>> GetSettingsAsync(string[] key, CancellationToken cancellationToken);
    Task<string> GetBaseUrlAsync(CancellationToken cancellationToken);
    Task<bool> HasSmsConfigAsync(CancellationToken cancellationToken);

}
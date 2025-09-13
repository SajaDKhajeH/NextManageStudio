namespace Studio.Domain.Repositories;

public interface ISettingRepo
{
    Task<string> GetSettingAsync(string key, CancellationToken cancellationToken);
    Task<Dictionary<string, string>> GetSettingsAsync(string[] key, CancellationToken cancellationToken);
}
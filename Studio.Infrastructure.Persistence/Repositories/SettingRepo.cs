using Microsoft.EntityFrameworkCore;
using Studio.Application.Common;
using Studio.Domain.Repositories;

namespace Studio.Infrastructure.Persistence.Repositories;

public class SettingRepo(IStudioUnitOfWork uow) : ISettingRepo
{
    public async Task<string?> GetSettingAsync(string key, CancellationToken cancellationToken)
    {
        return await uow.Settings
            .Where(x => x.Key == key)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Dictionary<string, string>> GetSettingsAsync(string[] keys, CancellationToken cancellationToken)
    {
        var settings = await uow.Settings
            .Where(x => keys.Contains(x.Key))
            .Select(x => new { x.Key, x.Value })
            .ToListAsync(cancellationToken);

        return settings.ToDictionary(x => x.Key, x => x.Value);
    }
}
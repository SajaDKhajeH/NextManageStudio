using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Seed;

internal static class SettingSeed
{
    public static Setting[] Get()
    {
        return
        [
            new Setting
            {
                Id = 1,
                TenantId = 1,
                Key = Shared.Constants.SettingKeys.IsToman,
                Value = "1"
            },
            new Setting
            {
                Id = 2,
                TenantId = 1,
                Key = Shared.Constants.SettingKeys.StudioName,
                Value = "Mahya"
            },
            new Setting
            {
                Id = 3,
                TenantId = 1,
                Key = Shared.Constants.SettingKeys.KavenegarApiKey,
                Value = "KavenegarApiKey"
            },
            new Setting
            {
                Id = 4,
                TenantId = 1,
                Key = Shared.Constants.SettingKeys.KavenegarSender,
                Value = "KavenegarSender"
            }
        ];
    }
}

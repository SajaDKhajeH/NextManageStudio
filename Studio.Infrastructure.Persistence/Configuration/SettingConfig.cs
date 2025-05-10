using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration
{
    public class SettingConfig : IEntityTypeConfiguration<Setting>
    {
        public void Configure(EntityTypeBuilder<Setting> entity)
        {
            entity.HasKey(e => e.Id);

            entity.Property(c => c.Key)
                .HasMaxLength(127)
                .IsUnicode(false)
                .IsRequired();

            entity.Property(c => c.Value)
                .HasMaxLength(255)
                .IsRequired();

            entity.HasData(new Setting
            {
                Id = 1,
                TenantId = 1,
                Key = Shared.Constants.SettingKeys.IsToman,
                Value = "1"
            });

            entity.HasData(new Setting
            {
                Id = 2,
                TenantId = 1,
                Key = Shared.Constants.SettingKeys.StudioName,
                Value = "Mahya"
            });

            entity.HasData(new Setting
            {
                Id = 3,
                TenantId = 1,
                Key = Shared.Constants.SettingKeys.KavenegarApiKey,
                Value = "KavenegarApiKey"
            });

            entity.HasData(new Setting
            {
                Id = 4,
                TenantId = 1,
                Key = Shared.Constants.SettingKeys.KavenegarSender,
                Value = "KavenegarSender"
            });
        }
    }
}

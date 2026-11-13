using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class SettingConfig : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> entity)
    {

        entity.HasKey(e => e.Id);

        // PERSIST-05: one value per tenant and key (SingleOrDefault readers threw on duplicates).
        entity.HasIndex(e => new { e.TenantId, e.Key })
            .IsUnique()
            .HasDatabaseName("UX_Setting_TenantId_Key");

        entity.Property(c => c.Key)
            .HasMaxLength(127)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(c => c.Value)
            .HasMaxLength(255)
            .IsRequired();

    }
}

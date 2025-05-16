using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Configuration;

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

        entity.HasData(SettingSeed.Get());
    }
}

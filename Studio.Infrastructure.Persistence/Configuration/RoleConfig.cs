using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Configuration;

public class RoleConfig : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> entity)
    {
        entity.Property(u => u.Title)
            .HasMaxLength(59)
            .IsRequired();

        entity.Property(u => u.Name)
            .IsUnicode(false)
            .HasMaxLength(59)
            .IsRequired();

        entity.HasData(RoleSeed.Get());
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Configuration;

public class RoleConfig : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> entity)
    {
        entity.Property(x => x.Title)
            .HasMaxLength(59)
            .IsRequired();

        entity.Property(x => x.Name)
            .IsUnicode(false)
            .HasMaxLength(59)
            .IsRequired();

        entity
            .HasMany(x => x.RoleUsers)
            .WithOne(x => x.Role)
            .HasForeignKey(x => x.RoleId);
        //entity.HasData(RoleSeed.Get());
    }
}

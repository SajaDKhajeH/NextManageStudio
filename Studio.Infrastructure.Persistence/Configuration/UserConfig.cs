using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Configuration;

public class UserConfig : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(u => u.FirstName)
            .HasMaxLength(59)
            .IsRequired();

        entity.Property(u => u.LastName)
            .HasMaxLength(59)
            .IsRequired();

        entity.Property(u => u.UserName)
            .HasMaxLength(59)
            .IsRequired();

        entity.Property(u => u.Password)
            .HasMaxLength(59)
            .IsRequired();

        entity.Property(p => p.Phone)
            .HasMaxLength(59);

        entity.Property(p => p.Description)
            .HasMaxLength(4000);

        entity.Property(p => p.Address)
            .HasMaxLength(4000);

        entity.HasMany(x => x.Roles)
            .WithMany();

        entity.HasData(UserSeed.Get());
    }
}
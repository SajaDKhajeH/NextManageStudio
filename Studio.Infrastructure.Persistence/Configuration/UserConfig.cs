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

        entity.Property(x => x.FirstName)
            .HasMaxLength(59)
            .IsRequired();

        entity.Property(x => x.LastName)
            .HasMaxLength(59)
            .IsRequired();

        entity.Property(x => x.UserName)
            .HasMaxLength(59)
            .IsRequired();

        entity.Property(x => x.Password)
            .HasMaxLength(256) // PBKDF2 (Identity v3) hash = 84 chars; headroom for future algorithms
            .IsRequired();

        entity.Property(p => p.Phone)
            .HasMaxLength(59);

        entity.Property(p => p.Description)
            .HasMaxLength(4000);

        entity.Property(p => p.Address)
            .HasMaxLength(4000);

        entity.HasData(UserSeed.GetAdmin());
    }
}
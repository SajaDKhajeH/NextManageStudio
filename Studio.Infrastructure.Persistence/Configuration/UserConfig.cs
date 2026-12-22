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

        // PERSIST-05: a login name is unique among the live users of a tenant (Person/User share the table — TPH).
        // Users without a login name (empty) are not constrained.
        entity.HasIndex(x => new { x.TenantId, x.UserName })
            .IsUnique()
            .HasDatabaseName("UX_User_TenantId_UserName")
            .HasFilter("[Discriminator] = N'User' AND [Deleted] = 0 AND [UserName] IS NOT NULL AND [UserName] <> N''");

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

        // Person and User share one table: without a database default, rows written without this column stay NULL,
        // which cannot be read into a bool.
        entity.Property(x => x.MustChangePassword)
            .HasDefaultValue(false);

        entity.Property(p => p.Phone)
            .HasMaxLength(59);

        entity.Property(p => p.Description)
            .HasMaxLength(4000);

        entity.Property(p => p.Address)
            .HasMaxLength(4000);

        entity.HasData(UserSeed.GetAdmin());
    }
}
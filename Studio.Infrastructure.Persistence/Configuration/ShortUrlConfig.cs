using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration
{
    public class ShortUrlConfig : IEntityTypeConfiguration<ShortUrl>
    {
        public void Configure(EntityTypeBuilder<ShortUrl> entity)
        {
            entity.SetCreatableEntityConfig();

            // PERSIST-05: the token is the public lookup key of a link.
            entity.HasIndex(x => x.Token)
                .IsUnique()
                .HasDatabaseName("UX_ShortUrl_Token");

            entity.Property(x => x.Token)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Url)
                .HasMaxLength(2048)
                .IsRequired();

            entity.Property(x => x.JsonData)
                .HasMaxLength(4000)
                .IsUnicode(true)
                .IsRequired();

            entity.Property(x => x.ExpiresAt)
                .HasColumnType("datetime2(0)")
                .IsRequired(false);

            entity.Property(x => x.LastClickJsonInfo)
                .HasMaxLength(4000)
                .IsUnicode(true)
                .IsRequired(false);

            entity.Property(x => x.UsedAt)
                  .HasColumnType("datetime2(0)");

            entity.Property(x => x.IsActive)
                .IsRequired();
        }
    }
}

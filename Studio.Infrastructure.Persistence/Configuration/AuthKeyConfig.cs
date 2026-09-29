using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class AuthKeyConfig : IEntityTypeConfiguration<AuthKey>
{
    public void Configure(EntityTypeBuilder<AuthKey> entity)
    {
        entity.HasKey(e => e.Id);

        entity.Property(e => e.Key)
            .HasMaxLength(20)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(e => e.Authenticated)
            .IsRequired()
            .HasDefaultValue(false);

        entity.Property(e => e.ExpirationTime)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        entity.Property(e => e.IpAddress)
            .HasMaxLength(45)
            .IsUnicode(false)
            .IsRequired(false);

        entity.Property(e => e.CreationTime)
            .HasColumnType("datetime2(0)")
            .HasDefaultValueSql("GETDATE()")
            .IsRequired();

        entity.Property(e => e.AuthenticatedTime)
        .HasColumnType("datetime2(0)");

        // Index for faster lookups
        entity.HasIndex(e => e.Authenticated);
        entity.HasIndex(e => e.ExpirationTime);
    }
}

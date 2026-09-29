using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class OTPRateLimitConfig : IEntityTypeConfiguration<OTPRateLimit>
{
    public void Configure(EntityTypeBuilder<OTPRateLimit> entity)
    {
        entity.HasKey(e => e.Id);

        entity.Property(e => e.MobileNumber)
            .HasMaxLength(20)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(e => e.AttemptCount)
            .IsRequired()
            .HasDefaultValue(0);

        entity.Property(e => e.NextAllowedRequestTime)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        entity.Property(e => e.BlockedUntil)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        entity.Property(e => e.IpAddress)
            .HasMaxLength(45)
            .IsUnicode(false)
            .IsRequired(false);

        entity.Property(e => e.LastRequestTime)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        entity.Property(e => e.SessionStartTime)
            .HasColumnType("datetime2(0)")
            .IsRequired();


        entity.Property(e => e.CreationTime)
            .HasColumnType("datetime2(0)")
            .IsRequired();


        entity.Property(e => e.ModifiedTime)
            .HasColumnType("datetime2(0)");

        // Indexes for faster lookups
        entity.HasIndex(e => e.MobileNumber);
        entity.HasIndex(e => e.BlockedUntil);
        entity.HasIndex(e => e.NextAllowedRequestTime);
    }
}

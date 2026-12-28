using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class NotificationConfig : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(e => e.SendAt)
            .HasColumnType("datetime2(0)")
            .HasDefaultValueSql("GETDATE()")
            .IsRequired();

        entity.Property(e => e.FailedTime)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);


        entity.Property(e => e.SentTime)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        entity.Property(e => e.Text)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(e => e.FailedText)
            .HasMaxLength(4000)
            .IsRequired(false);

        entity.Property(e => e.SuccessId)
            .HasMaxLength(127)
            .IsRequired(false);

        entity.Property(e => e.Mobile)
            .HasMaxLength(20)
            .IsUnicode(false)
            .IsRequired(false);

        entity.Property(e => e.OccasionKey)
            .HasMaxLength(40)
            .IsUnicode(false)
            .IsRequired(false);

        entity.HasIndex(e => new { e.TenantId, e.OccasionKey })
            .HasFilter("[OccasionKey] IS NOT NULL");

        // SEC-A02: attempt counter for OTP codes (existing rows start at 0).
        entity.Property(e => e.OTPVerifyAttempts)
            .IsRequired();
    }
}

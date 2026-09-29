using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class NotificationScheduleConfig : IEntityTypeConfiguration<NotificationSchedule>
{
    public void Configure(EntityTypeBuilder<NotificationSchedule> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(e => e.SendAt)
            .HasColumnType("datetime2(0)")
            .HasDefaultValueSql("GETDATE()")
            .IsRequired(true);

        entity.Property(e => e.SentAt)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);


        entity.Property(e => e.EntityName)
            .HasMaxLength(64)
            .IsRequired(true);


        entity.Property(e => e.CustomTemplateText)
            .HasMaxLength(4000)
            .IsRequired(false);

        entity.Property(e => e.CancelDesc)
            .HasMaxLength(4000)
            .IsRequired(false);
    }
}

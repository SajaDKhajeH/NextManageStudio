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

        // Project/invoice rows reference a global template; appointment rows use TemplateKey instead (TemplateId null).
        entity.HasOne(x => x.Template)
            .WithMany()
            .HasForeignKey(x => x.TemplateId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(x => new { x.TenantId, x.OperationId, x.EntityName, x.EntityId, x.TemplateId, x.TemplateKey })
            .IsUnique()
            .HasFilter("[OperationId] IS NOT NULL");

        // At most one waiting SMS per project and preparation step, also when two people move the card at once.
        entity.HasIndex(x => new { x.TenantId, x.EntityId, x.StepId })
            .IsUnique()
            .HasFilter("[StepId] IS NOT NULL AND [SentAt] IS NULL AND [Canceled] = 0 AND [Deleted] = 0");

        entity.HasIndex(x => new { x.TenantId, x.FlowActionId }).HasFilter("[FlowActionId] IS NOT NULL");

        entity.Property(e => e.SendAt)
            .HasColumnType("datetime2(0)")
            .HasDefaultValueSql("GETDATE()")
            .IsRequired(true);

        entity.Property(e => e.SentAt)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);


        entity.Property(e => e.TemplateKey)
            .HasMaxLength(31)
            .IsUnicode(false)
            .IsRequired(false);

        entity.Property(e => e.EntityName)
            .HasMaxLength(64)
            .IsRequired(true);


        entity.Property(e => e.CustomTemplateText)
            .HasMaxLength(4000)
            .IsRequired(false);

        // INFRA-01: worker retry bookkeeping.
        entity.Property(e => e.FailCount)
            .HasDefaultValue(0)
            .IsRequired();

        entity.Property(e => e.LastError)
            .HasMaxLength(1000)
            .IsRequired(false);

        entity.Property(e => e.CancelDesc)
            .HasMaxLength(4000)
            .IsRequired(false);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Alerts;

namespace Studio.Infrastructure.Persistence.Configuration.Alerts;

public class AlertSettingsConfig : IEntityTypeConfiguration<AlertSettings>
{
    public void Configure(EntityTypeBuilder<AlertSettings> e)
    {
        e.ToTable("AlertSettings");
        e.HasKey(x => x.Id);
        e.Property(x => x.DigestTime).HasColumnType("time(0)");
        e.Property(x => x.QuietStart).HasColumnType("time(0)");
        e.Property(x => x.QuietEnd).HasColumnType("time(0)");
        e.Property(x => x.LastDigestLocalDate).HasColumnType("date");
        e.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(0)");
        e.Property(x => x.RowVersion).IsRowVersion();
        e.HasIndex(x => x.TenantId).IsUnique().HasDatabaseName("UX_AlertSettings_Tenant");
    }
}

public class AlertRuleConfig : IEntityTypeConfiguration<AlertRule>
{
    public void Configure(EntityTypeBuilder<AlertRule> e)
    {
        e.ToTable("AlertRule");
        e.HasKey(x => x.Id);
        e.Property(x => x.Title).HasMaxLength(AlertRule.TitleMaxLength).IsRequired();
        e.Property(x => x.Condition).HasMaxLength(AlertRule.ConditionMaxLength).IsUnicode(false).IsRequired();
        e.Property(x => x.Category).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Priority).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Recipients).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(0)");
        e.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(0)");
        e.Property(x => x.RowVersion).IsRowVersion();
        e.HasMany(x => x.Scopes).WithOne(x => x.Rule).HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(x => new { x.TenantId, x.Condition, x.Enabled }).HasDatabaseName("IX_AlertRule_Tenant_Condition");
    }
}

public class AlertRuleScopeConfig : IEntityTypeConfiguration<AlertRuleScope>
{
    public void Configure(EntityTypeBuilder<AlertRuleScope> e)
    {
        e.ToTable("AlertRuleScope");
        e.HasKey(x => x.Id);
        e.Property(x => x.Kind).HasConversion<byte>().HasColumnType("tinyint");
        e.HasIndex(x => new { x.RuleId, x.Kind, x.ValueId }).IsUnique().HasDatabaseName("UX_AlertRuleScope_Rule_Kind_Value");
        e.HasIndex(x => new { x.TenantId, x.Kind, x.ValueId }).HasDatabaseName("IX_AlertRuleScope_Tenant_Kind_Value");
    }
}

public class AlertConfig : IEntityTypeConfiguration<Alert>
{
    /// <summary>Active status value, spelled out for the filtered unique index.</summary>
    private const byte Active = (byte)Studio.Domain.Enums.AlertStatus.Active;

    public void Configure(EntityTypeBuilder<Alert> e)
    {
        e.ToTable("Alert");
        e.HasKey(x => x.Id);
        e.Property(x => x.Condition).HasMaxLength(AlertRule.ConditionMaxLength).IsUnicode(false).IsRequired();
        e.Property(x => x.OccurrenceKey).HasMaxLength(Alert.OccurrenceMaxLength).IsUnicode(false).IsRequired();
        e.Property(x => x.Category).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.SourceKind).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Priority).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Status).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Title).HasMaxLength(AlertRule.TitleMaxLength);
        e.Property(x => x.CustomerName).HasMaxLength(200);
        e.Property(x => x.OwnerName).HasMaxLength(200);
        e.Property(x => x.AcceptedByName).HasMaxLength(200);
        e.Property(x => x.Detail).HasMaxLength(Alert.DetailMaxLength);
        e.Property(x => x.RuleFingerprint).HasMaxLength(Alert.FingerprintMaxLength).IsUnicode(false);
        e.Property(x => x.OwnerUserIds).HasMaxLength(Alert.OwnerIdsMaxLength).IsUnicode(false);
        foreach (var p in new[] { nameof(Alert.CreatedAtUtc), nameof(Alert.UpdatedAtUtc), nameof(Alert.ResolvedAtUtc),
                     nameof(Alert.AcceptedAtUtc), nameof(Alert.EscalatedAtUtc), nameof(Alert.LastReminderAtUtc) })
            e.Property(p).HasColumnType("datetime2(0)");
        e.Property(x => x.RowVersion).IsRowVersion();

        // One active problem per tenant + condition + source + occurrence (concurrent workers cannot duplicate).
        e.HasIndex(x => new { x.TenantId, x.Condition, x.SourceKind, x.SourceId, x.OccurrenceKey })
            .IsUnique().HasFilter($"[Status] = {Active}").HasDatabaseName("UX_Alert_ActiveSource");
        e.HasIndex(x => new { x.TenantId, x.Status, x.Category, x.Priority }).HasDatabaseName("IX_Alert_Tenant_State");
        e.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAtUtc }).HasDatabaseName("IX_Alert_Tenant_Created");
        e.HasIndex(x => new { x.TenantId, x.RuleId, x.Status }).HasDatabaseName("IX_Alert_Tenant_Rule");
    }
}

public class AlertUserStateConfig : IEntityTypeConfiguration<AlertUserState>
{
    public void Configure(EntityTypeBuilder<AlertUserState> e)
    {
        e.ToTable("AlertUserState");
        e.HasKey(x => x.Id);
        e.Property(x => x.ReadAtUtc).HasColumnType("datetime2(0)");
        e.Property(x => x.SnoozeUntilUtc).HasColumnType("datetime2(0)");
        e.HasIndex(x => new { x.AlertId, x.UserId }).IsUnique().HasDatabaseName("UX_AlertUserState_Alert_User");
        e.HasIndex(x => new { x.TenantId, x.UserId }).HasDatabaseName("IX_AlertUserState_Tenant_User");
    }
}

public class AlertEventConfig : IEntityTypeConfiguration<AlertEvent>
{
    public void Configure(EntityTypeBuilder<AlertEvent> e)
    {
        e.ToTable("AlertEvent");
        e.HasKey(x => x.Id);
        e.Property(x => x.Type).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.AtUtc).HasColumnType("datetime2(0)");
        e.Property(x => x.Text).HasMaxLength(AlertEvent.TextMaxLength);
        e.HasIndex(x => new { x.TenantId, x.AlertId, x.AtUtc }).HasDatabaseName("IX_AlertEvent_Tenant_Alert");
    }
}

public class AlertOutboxConfig : IEntityTypeConfiguration<AlertOutbox>
{
    public void Configure(EntityTypeBuilder<AlertOutbox> e)
    {
        e.ToTable("AlertOutbox");
        e.HasKey(x => x.Id);
        e.Property(x => x.Kind).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Status).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.IdempotencyKey).HasMaxLength(AlertOutbox.KeyMaxLength).IsUnicode(false).IsRequired();
        e.Property(x => x.LastError).HasMaxLength(300);
        e.Property(x => x.DueAtUtc).HasColumnType("datetime2(0)");
        e.Property(x => x.NextAttemptAtUtc).HasColumnType("datetime2(0)");
        e.Property(x => x.SentAtUtc).HasColumnType("datetime2(0)");
        e.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique().HasDatabaseName("UX_AlertOutbox_Key");
        e.HasIndex(x => new { x.Status, x.NextAttemptAtUtc }).HasDatabaseName("IX_AlertOutbox_Pending");
        e.HasIndex(x => new { x.TenantId, x.UserId, x.SentAtUtc }).HasDatabaseName("IX_AlertOutbox_User_Sent");
    }
}

public class ProductionTransitionConfig : IEntityTypeConfiguration<ProductionTransition>
{
    public void Configure(EntityTypeBuilder<ProductionTransition> e)
    {
        e.ToTable("ProductionTransition");
        e.HasKey(x => x.Id);
        e.Property(x => x.Kind).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.EnteredAtUtc).HasColumnType("datetime2(3)");
        e.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.NoAction);
        e.HasIndex(x => new { x.TenantId, x.ProjectId, x.Kind, x.EnteredAtUtc }).HasDatabaseName("IX_ProductionTransition_Project");
    }
}

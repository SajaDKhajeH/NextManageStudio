using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Surveys;

namespace Studio.Infrastructure.Persistence.Configuration.Surveys;

public class SurveyInvitationConfig : IEntityTypeConfiguration<SurveyInvitation>
{
    public void Configure(EntityTypeBuilder<SurveyInvitation> e)
    {
        e.ToTable("SurveyInvitation", "base");
        e.HasKey(x => x.Id);
        e.Property(x => x.Status).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Receiver).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.ApprovedReceiver).HasConversion<byte?>().HasColumnType("tinyint");
        e.Property(x => x.Mode).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.SnapshotJson).IsRequired();
        e.Property(x => x.EventTitle).HasMaxLength(200);
        e.Property(x => x.StatusReason).HasMaxLength(300);
        e.Property(x => x.LastError).HasMaxLength(300);
        e.Property(x => x.RecipientMask).HasMaxLength(20);
        e.Property(x => x.ProviderMessageId).HasMaxLength(100);
        e.Property(x => x.TokenHash).HasMaxLength(64).IsUnicode(false);
        e.Property(x => x.TokenProtected).HasMaxLength(600).IsUnicode(false);
        foreach (var p in new[] { nameof(SurveyInvitation.EnteredAtUtc), nameof(SurveyInvitation.DueAtUtc), nameof(SurveyInvitation.CreatedAtUtc) })
            e.Property(p).HasColumnType("datetime2(0)");
        foreach (var p in new[] { nameof(SurveyInvitation.SentAtUtc), nameof(SurveyInvitation.ExpiresAtUtc), nameof(SurveyInvitation.AnsweredAtUtc),
                     nameof(SurveyInvitation.CancelledAtUtc), nameof(SurveyInvitation.NextAttemptAtUtc), nameof(SurveyInvitation.ReminderDueAtUtc),
                     nameof(SurveyInvitation.ReminderSentAtUtc) })
            e.Property(p).HasColumnType("datetime2(0)");
        e.Property(x => x.RowVersion).IsRowVersion();

        // One invitation per project and status, whatever the retries, workers or rule edits (the database is the guard).
        e.HasIndex(x => new { x.TenantId, x.ProjectId, x.ProjectStatusId }).IsUnique().HasDatabaseName("UX_SurveyInvitation_ProjectStatus");
        e.HasIndex(x => x.TokenHash).IsUnique().HasFilter("[TokenHash] IS NOT NULL").HasDatabaseName("UX_SurveyInvitation_TokenHash");
        e.HasIndex(x => new { x.Status, x.NextAttemptAtUtc }).HasDatabaseName("IX_SurveyInvitation_Pending");
        e.HasIndex(x => new { x.TenantId, x.Status, x.DueAtUtc }).HasDatabaseName("IX_SurveyInvitation_Tenant_Status");
    }
}

public class SurveyAnswerConfig : IEntityTypeConfiguration<SurveyAnswer>
{
    public void Configure(EntityTypeBuilder<SurveyAnswer> e)
    {
        e.ToTable("SurveyAnswer", "base");
        e.HasKey(x => x.Id);
        e.Property(x => x.ResponsesJson).IsRequired();
        e.Property(x => x.Score).HasColumnType("decimal(4,2)");
        e.Property(x => x.AnsweredAtUtc).HasColumnType("datetime2(0)");
        // At most one answer per invitation, enforced atomically with the answered transition.
        e.HasIndex(x => x.InvitationId).IsUnique().HasDatabaseName("UX_SurveyAnswer_Invitation");
        e.HasIndex(x => new { x.TenantId, x.AnsweredAtUtc });
    }
}

public class SurveyFollowupConfig : IEntityTypeConfiguration<SurveyFollowup>
{
    public void Configure(EntityTypeBuilder<SurveyFollowup> e)
    {
        e.ToTable("SurveyFollowup", "base");
        e.HasKey(x => x.Id);
        e.Property(x => x.Status).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Note).HasMaxLength(500);
        e.Property(x => x.LastError).HasMaxLength(300);
        e.Property(x => x.DueAtUtc).HasColumnType("datetime2(0)");
        e.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(0)");
        e.Property(x => x.NextAttemptAtUtc).HasColumnType("datetime2(0)");
        e.HasIndex(x => x.AnswerId).IsUnique().HasDatabaseName("UX_SurveyFollowup_Answer");
        e.HasIndex(x => new { x.TenantId, x.Status });
    }
}

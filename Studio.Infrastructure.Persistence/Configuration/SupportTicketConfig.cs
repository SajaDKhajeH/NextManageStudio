using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Configuration;

public class SupportTicketConfig : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> entity)
    {
        entity.ToTable("SupportTicket");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Description).HasMaxLength(SupportTicket.TextMaxLength).IsRequired();
        entity.Property(x => x.Expected).HasMaxLength(SupportTicket.TextMaxLength);
        entity.Property(x => x.ReporterName).HasMaxLength(SupportTicket.NameMaxLength);
        entity.Property(x => x.ReporterRole).HasMaxLength(SupportTicket.NameMaxLength);
        entity.Property(x => x.PageUrl).HasMaxLength(SupportTicket.PageUrlMaxLength);
        entity.Property(x => x.AppVersion).HasMaxLength(SupportTicket.AppVersionMaxLength);
        entity.Property(x => x.UserAgent).HasMaxLength(SupportTicket.UserAgentMaxLength);
        entity.Property(x => x.Viewport).HasMaxLength(SupportTicket.ViewportMaxLength);
        entity.Property(x => x.StatusNote).HasMaxLength(SupportTicket.NoteMaxLength);
        entity.Property(x => x.StatusChangedBy).HasMaxLength(SupportTicket.NameMaxLength);
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.StatusChangedUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.ClosedUtc).HasColumnType("datetime2(3)");
        entity.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.NoAction);
        entity.HasMany(x => x.Attachments).WithOne().HasForeignKey(x => x.SupportTicketId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => new { x.TenantId, x.ClientRequestId }).IsUnique();
        entity.HasIndex(x => new { x.TenantId, x.CreatedById, x.CreatedUtc });
        entity.HasIndex(x => new { x.Status, x.CreatedUtc });
        entity.Property(x => x.Kind).HasConversion<byte>().HasColumnType("tinyint").HasDefaultValue(SupportTicketKind.Report)
            .HasSentinel((SupportTicketKind)0);
        entity.HasIndex(x => new { x.Kind, x.AwaitingSupport, x.Id });
    }
}

public class SupportTicketMessageConfig : IEntityTypeConfiguration<SupportTicketMessage>
{
    public void Configure(EntityTypeBuilder<SupportTicketMessage> entity)
    {
        entity.ToTable("SupportTicketMessage");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Text).HasMaxLength(SupportTicket.TextMaxLength).IsRequired();
        entity.Property(x => x.SenderName).HasMaxLength(SupportTicket.NameMaxLength);
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(3)");
        entity.HasOne<SupportTicket>().WithMany().HasForeignKey(x => x.SupportTicketId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => new { x.TenantId, x.ClientRequestId }).IsUnique();
        entity.HasIndex(x => new { x.TenantId, x.SenderUserId, x.CreatedUtc });
        entity.HasIndex(x => x.SupportTicketId);
    }
}

public class SupportTicketAttachmentConfig : IEntityTypeConfiguration<SupportTicketAttachment>
{
    public void Configure(EntityTypeBuilder<SupportTicketAttachment> entity)
    {
        entity.ToTable("SupportTicketAttachment");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.ContentType).HasMaxLength(30).IsRequired();
        entity.Property(x => x.Content).IsRequired();
        entity.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.NoAction);
    }
}

public class SupportTicketOutboxConfig : IEntityTypeConfiguration<SupportTicketOutbox>
{
    public void Configure(EntityTypeBuilder<SupportTicketOutbox> entity)
    {
        entity.ToTable("SupportTicketOutbox");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.LastError).HasMaxLength(SupportTicketOutbox.ErrorMaxLength);
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.NextAttemptUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.SentUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.AbandonedUtc).HasColumnType("datetime2(3)");
        entity.HasOne(x => x.Ticket).WithMany().HasForeignKey(x => x.SupportTicketId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => x.NextAttemptUtc).HasFilter("[SentUtc] IS NULL AND [AbandonedUtc] IS NULL");
    }
}

public class SupportNotificationSettingConfig : IEntityTypeConfiguration<SupportNotificationSetting>
{
    public void Configure(EntityTypeBuilder<SupportNotificationSetting> entity)
    {
        entity.ToTable("SupportNotificationSetting");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.TelegramChatId).HasMaxLength(SupportNotificationSetting.ChatIdMaxLength);
        entity.Property(x => x.EitaaChatId).HasMaxLength(SupportNotificationSetting.ChatIdMaxLength);
        entity.Property(x => x.UpdatedBy).HasMaxLength(SupportTicket.NameMaxLength);
        entity.Property(x => x.UpdatedUtc).HasColumnType("datetime2(3)");
    }
}

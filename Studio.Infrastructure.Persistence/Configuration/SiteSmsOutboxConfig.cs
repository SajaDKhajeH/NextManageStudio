using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class SiteSmsOutboxConfig : IEntityTypeConfiguration<SiteSmsOutbox>
{
    public void Configure(EntityTypeBuilder<SiteSmsOutbox> entity)
    {
        entity.ToTable("SiteSmsOutbox");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Kind).HasMaxLength(40).IsUnicode(false).IsRequired();
        entity.Property(x => x.Mobile).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(x => x.Text).HasMaxLength(700).IsRequired();
        entity.Property(x => x.LastError).HasMaxLength(300);
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.SentUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.LastAttemptUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<BookingRequest>().WithMany().HasForeignKey(x => x.BookingRequestId).OnDelete(DeleteBehavior.Cascade);
        // The same message to the same number for the same request is staged once, whatever happens twice.
        entity.HasIndex(x => new { x.BookingRequestId, x.Kind, x.Mobile }).IsUnique().HasDatabaseName("UX_SiteSmsOutbox_Request_Kind_Mobile");
        entity.HasIndex(x => new { x.SentUtc, x.Canceled, x.CreatedUtc }).HasDatabaseName("IX_SiteSmsOutbox_Due");
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class BookingRequestConfig : IEntityTypeConfiguration<BookingRequest>
{
    public void Configure(EntityTypeBuilder<BookingRequest> entity)
    {
        entity.ToTable("BookingRequest");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.PublicCode).HasMaxLength(BookingRequest.CodeLength).IsUnicode(false).IsRequired();
        entity.Property(x => x.Mobile).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(x => x.Status).HasConversion<byte>();
        entity.Property(x => x.PaymentMethod).HasConversion<byte?>();
        entity.Property(x => x.Date).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(x => x.MiladiDate).HasColumnType("date");
        entity.Property(x => x.Time).HasColumnType("time(0)");
        entity.Property(x => x.EndTime).HasColumnType("time(0)");
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.ExpiresUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.SubmittedUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.DepositAmount).HasColumnType("decimal(18,0)").HasDefaultValue(0m);
        entity.Property(x => x.FamilyCreated).HasDefaultValue(false);
        entity.Property(x => x.PeopleJson).HasColumnType("nvarchar(max)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<Schedule>().WithMany().HasForeignKey(x => x.ScheduleId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.NoAction);
        // A chosen sample is retired, never deleted, while a request points at it (DeleteSiteMediaCommand).
        entity.HasOne<SiteMedia>().WithMany().HasForeignKey(x => x.SampleMediaId).OnDelete(DeleteBehavior.NoAction);

        entity.HasIndex(x => new { x.TenantId, x.PublicCode }).IsUnique().HasDatabaseName("UX_BookingRequest_Tenant_Code");
        entity.HasIndex(x => new { x.TenantId, x.ClientRequestId }).IsUnique()
            .HasFilter("[ClientRequestId] IS NOT NULL").HasDatabaseName("UX_BookingRequest_Tenant_ClientRequest");
        // What the capacity reads: live holds of a hall on a day.
        entity.HasIndex(x => new { x.TenantId, x.HallId, x.MiladiDate })
            .HasFilter("[Status] = 1").HasDatabaseName("IX_BookingRequest_Held");
        entity.HasIndex(x => new { x.TenantId, x.Status, x.ExpiresUtc }).HasDatabaseName("IX_BookingRequest_Status_Expires");
        entity.HasIndex(x => new { x.TenantId, x.Mobile, x.Status }).HasDatabaseName("IX_BookingRequest_Mobile");
        entity.HasIndex(x => x.SampleMediaId).HasFilter("[SampleMediaId] IS NOT NULL").HasDatabaseName("IX_BookingRequest_Sample");
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class BookingOtpConfig : IEntityTypeConfiguration<BookingOtp>
{
    public void Configure(EntityTypeBuilder<BookingOtp> entity)
    {
        entity.ToTable("BookingOtp");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Mobile).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(x => x.CodeHash).HasMaxLength(32).IsRequired();
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.ExpiresUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.ConsumedUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        // The newest code of a mobile, and the studio's daily count.
        entity.HasIndex(x => new { x.TenantId, x.Mobile, x.Id }).HasDatabaseName("IX_BookingOtp_Tenant_Mobile");
        entity.HasIndex(x => new { x.TenantId, x.CreatedUtc }).HasDatabaseName("IX_BookingOtp_Tenant_Created");
    }
}

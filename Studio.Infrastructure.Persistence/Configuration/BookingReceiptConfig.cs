using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class BookingReceiptConfig : IEntityTypeConfiguration<BookingReceipt>
{
    public void Configure(EntityTypeBuilder<BookingReceipt> entity)
    {
        entity.ToTable("BookingReceipt");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.ContentType).HasMaxLength(50).IsUnicode(false).IsRequired();
        entity.Property(x => x.Sha256).HasMaxLength(32).IsRequired();
        entity.Property(x => x.Content).HasColumnType("varbinary(max)").IsRequired();
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<BookingRequest>().WithMany().HasForeignKey(x => x.BookingRequestId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => new { x.TenantId, x.BookingRequestId }).HasDatabaseName("IX_BookingReceipt_Request");
    }
}

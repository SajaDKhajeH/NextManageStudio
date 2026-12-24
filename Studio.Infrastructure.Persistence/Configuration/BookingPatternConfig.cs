using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class BookingPatternConfig : IEntityTypeConfiguration<BookingPattern>
{
    public void Configure(EntityTypeBuilder<BookingPattern> entity)
    {
        entity.ToTable("BookingPattern");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Kind).HasConversion<byte>();
        entity.Property(x => x.Title).HasMaxLength(59).IsRequired();
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => new { x.TenantId, x.Kind }).IsUnique().HasDatabaseName("UX_BookingPattern_Tenant_Kind");
    }
}

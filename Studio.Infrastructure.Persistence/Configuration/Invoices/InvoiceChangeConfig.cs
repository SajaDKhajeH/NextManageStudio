using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoices;

namespace Studio.Infrastructure.Persistence.Configuration.Invoices;

public class InvoiceChangeConfig : IEntityTypeConfiguration<InvoiceChange>
{
    public void Configure(EntityTypeBuilder<InvoiceChange> entity)
    {
        entity.HasKey(ic => ic.Id);

        entity.Property(ic => ic.ChangeText)
        .HasMaxLength(4000)
        .IsRequired();

        entity.Property(ic => ic.CreatedById)
        .IsRequired();

        entity.Property(ic => ic.CreationTime)
            .HasColumnType("datetime2(0)")
            .IsRequired()
            .HasDefaultValueSql("GETDATE()");
    }
}

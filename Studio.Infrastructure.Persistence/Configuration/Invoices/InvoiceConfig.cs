using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoices;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Invoices;

public class InvoiceConfig : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> entity)
    {
        entity.SetBaseEntityConfig();

        // PERSIST-02: invoice numbers are unique per tenant (soft-deleted invoices keep theirs).
        entity.HasIndex(i => new { i.TenantId, i.InvoiceNumber })
            .IsUnique()
            .HasDatabaseName("UX_Invoice_TenantId_InvoiceNumber");

        entity.Property(i => i.Date)
        .HasMaxLength(10)
        .IsFixedLength()
        .IsUnicode(false)
        .IsRequired();

        entity.Property(i => i.DateMiladi)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        entity.Property(i => i.Guid)
            .HasColumnType("uniqueidentifier")
            .HasDefaultValueSql("NEWID()")
            .IsRequired();

        entity.Property(i => i.SumPrice)
        .IsRequired();

        entity.Property(i => i.Description)
        .HasMaxLength(4000)
        .IsRequired(false);

        entity.Property(i => i.IsArchive)
        .HasDefaultValue(false);

        entity
        .HasMany(i => i.InvoiceDetails)
        .WithOne(d => d.Invoice)
        .HasForeignKey(d => d.InvoiceId)
        .OnDelete(DeleteBehavior.Cascade);
    }
}

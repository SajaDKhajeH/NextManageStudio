using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoices;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Invoices;

public class InvoiceChangeConfig : IEntityTypeConfiguration<InvoiceChange>
{
    public void Configure(EntityTypeBuilder<InvoiceChange> entity)
    {
        entity.SetCreatableEntityConfig();

        entity.Property(ic => ic.ChangeText)
        .HasMaxLength(4000)
        .IsRequired();

        entity.HasOne(x => x.Invoice)
            .WithMany()
            .HasForeignKey(x => x.InvoiceId)
            .HasConstraintName("FK_InvoiceChange_Invoice_InvoiceId")
            .OnDelete(DeleteBehavior.Cascade);
    }
}

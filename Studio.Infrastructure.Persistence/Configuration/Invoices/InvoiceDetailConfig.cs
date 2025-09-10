using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoices;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Invoices;

public class InvoiceDetailConfig : IEntityTypeConfiguration<InvoiceDetail>
{
    public void Configure(EntityTypeBuilder<InvoiceDetail> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(d => d.Price)
         .HasColumnType("decimal(18,2)")
        .IsRequired();

        entity.Property(d => d.Count)
        .IsRequired();

        entity.Property(d => d.SumPrice)
         .HasColumnType("decimal(18,2)")
        .IsRequired();

        entity.Property(d => d.Description)
        .HasMaxLength(4000)
        .IsRequired(false);

        entity
        .HasOne(d => d.Invoice)
        .WithMany(i => i.InvoiceDetails)
        .HasForeignKey(d => d.InvoiceId)
        .OnDelete(DeleteBehavior.Cascade);

        entity
        .HasOne(d => d.Product)
        .WithMany()
        .HasForeignKey(d => d.ProductId)
        .OnDelete(DeleteBehavior.NoAction);
    }
}

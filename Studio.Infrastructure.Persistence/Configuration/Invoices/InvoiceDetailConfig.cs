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

        entity.HasKey(d => d.Id);

        entity
        .HasOne(d => d.Invoice)
        .WithMany(i => i.InvoiceDetails)
        .HasForeignKey(d => d.InvoiceId)
        .OnDelete(DeleteBehavior.Cascade);

        entity
        .HasOne(d => d.Product)
        .WithMany()
        .HasForeignKey(d => d.ProductId)
        .OnDelete(DeleteBehavior.Restrict);

        // تنظیم فیلد‌ها
        entity.Property(d => d.Price)
        .IsRequired();

        entity.Property(d => d.Count)
        .IsRequired();

        entity.Property(d => d.SumPrice)
        .IsRequired();

        entity.Property(d => d.Description)
        .HasMaxLength(4000);

        entity.Property(d => d.IsGift)
        .IsRequired();

        entity.Property(d => d.ShotCount)
        .IsRequired();
    }
}

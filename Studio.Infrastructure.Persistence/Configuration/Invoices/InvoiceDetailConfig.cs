using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoices;

namespace Studio.Infrastructure.Persistence.Configuration.Invoices;

public class InvoiceDetailConfig : IEntityTypeConfiguration<InvoiceDetail>
{
    public void Configure(EntityTypeBuilder<InvoiceDetail> builder)
    {
        // تنظیم کلید اصلی
        builder.HasKey(d => d.Id);

        // تنظیم روابط
        builder
        .HasOne(d => d.Invoice)
        .WithMany(i => i.InvoiceDetails)
        .HasForeignKey(d => d.InvoiceId)
        .OnDelete(DeleteBehavior.Cascade);

        builder
        .HasOne(d => d.Product)
        .WithMany()
        .HasForeignKey(d => d.ProductId)
        .OnDelete(DeleteBehavior.Restrict);

        // تنظیم فیلد‌ها
        builder.Property(d => d.Price)
        .IsRequired();

        builder.Property(d => d.Count)
        .IsRequired();

        builder.Property(d => d.SumPrice)
        .IsRequired();

        builder.Property(d => d.Desc)
        .HasMaxLength(500);

        builder.Property(d => d.IsGift)
        .IsRequired();

        builder.Property(d => d.ShotCount)
        .IsRequired();
    }
}

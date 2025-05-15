using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoices;

namespace Studio.Infrastructure.Persistence.Configuration.Invoices;

public class InvoiceChangeConfig : IEntityTypeConfiguration<InvoiceChange>
{
    public void Configure(EntityTypeBuilder<InvoiceChange> builder)
    {
        // تنظیم کلید اصلی
        builder.HasKey(ic => ic.Id);

        // تنظیم روابط
        builder
        .HasOne(ic => ic.Invoice)
        .WithOne(i => i.LastChange)
        .HasForeignKey<InvoiceChange>(ic => ic.InvoiceId)
        .OnDelete(DeleteBehavior.Cascade);

        // تنظیم فیلد‌ها
        builder.Property(ic => ic.ChangeText)
        .HasMaxLength(500)
        .IsRequired();

        builder.Property(ic => ic.CreatedBy)
        .IsRequired();

        builder.Property(ic => ic.CreationTime)
        .IsRequired();
    }
}

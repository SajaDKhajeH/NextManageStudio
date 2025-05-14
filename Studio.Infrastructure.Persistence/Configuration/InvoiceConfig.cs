using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoice;

namespace Studio.Infrastructure.Persistence.Configuration;

public class InvoiceConfig : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        // تنظیم کلید اصلی
        builder.HasKey(i => i.Id);

        // تنظیم روابط
        builder
        .HasOne(i => i.Family)
        .WithMany()
        .HasForeignKey(i => i.FamilyId)
        .OnDelete(DeleteBehavior.Cascade);

        builder
        .HasOne(i => i.TypePhotography)
        .WithMany()
        .HasForeignKey(i => i.TypePhotographyId)
        .OnDelete(DeleteBehavior.Restrict);

        builder
        .HasOne(i => i.Photographer)
        .WithMany()
        .HasForeignKey(i => i.PhotographerId)
        .OnDelete(DeleteBehavior.Restrict);

        builder
        .HasOne(i => i.Designer)
        .WithMany()
        .HasForeignKey(i => i.DesignerId)
        .OnDelete(DeleteBehavior.Restrict);

        builder
        .HasOne(i => i.LastChange)
        .WithOne(ic => ic.Invoice)
        .HasForeignKey<Invoice>(i => i.LastChangeId)
        .OnDelete(DeleteBehavior.Restrict);

        builder
        .HasMany(i => i.InvoiceDetails)
        .WithOne(d => d.Invoice)
        .HasForeignKey(d => d.InvoiceId)
        .OnDelete(DeleteBehavior.Cascade);

        // تنظیم فیلد‌ها
        builder.Property(i => i.Date)
        .HasMaxLength(50)
        .IsRequired();

        builder.Property(i => i.DateMiladi)
        .IsRequired();

        builder.Property(i => i.SumPrice)
        .IsRequired();

        builder.Property(i => i.Desc)
        .HasMaxLength(500);

        builder.Property(i => i.IsGift)
        .IsRequired();

        builder.Property(i => i.IsArchive)
        .HasDefaultValue(false);
    }
}

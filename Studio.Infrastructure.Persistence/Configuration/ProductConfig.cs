using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ProductConfig : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        // تنظیم کلید اصلی
        builder.HasKey(p => p.Id);

        // تنظیم فیلد‌ها
        builder.Property(p => p.Title)
        .HasMaxLength(255)
        .IsRequired();
    }
}

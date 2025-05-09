using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ProductConfig : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Title)
        .HasMaxLength(255)
        .IsRequired();

        builder.Property(p => p.SalePrice)
        .HasColumnType("decimal(18, 0)");

        builder.Property(p => p.BuyPriceInitialInventory)
        .HasColumnType("decimal(18, 0)");

        builder.Property(p => p.InitialInventoryCount);

        builder.Property(p => p.CheckInventory)
        .HasDefaultValue(false);

        builder.Property(p => p.Desc)
        .HasMaxLength(1001);

        // Navigation property
        builder.HasOne(p => p.Group)
        .WithMany()
        .HasForeignKey(p => p.GroupId)
        .OnDelete(DeleteBehavior.Cascade);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ProductConfig : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> entity)
    {
        entity.SetBaseEntityConfig();
        entity.HasKey(p => p.Id);

        entity.Property(p => p.Title)
        .HasMaxLength(255)
        .IsRequired();

        entity.Property(p => p.SalePrice)
        .HasColumnType("decimal(18, 0)");

        entity.Property(p => p.BuyPriceInitialInventory)
        .HasColumnType("decimal(18, 0)");

        entity.Property(p => p.InitialInventoryCount);

        entity.Property(p => p.CheckInventory)
        .HasDefaultValue(false);

        entity.Property(p => p.Description)
        .HasMaxLength(4000);

        entity.HasOne(p => p.Group)
        .WithMany()
        .HasForeignKey(p => p.GroupId)
        .OnDelete(DeleteBehavior.Cascade);
    }
}

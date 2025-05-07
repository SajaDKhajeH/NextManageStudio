using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ItemConfig : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder
        .HasOne(d => d.Category)
        .WithMany(dt => dt.Items)
        .HasForeignKey(d => d.CategoryId)
        .OnDelete(DeleteBehavior.Cascade);

        builder
            .Property(d => d.Title)
            .HasMaxLength(255)
            .IsRequired();

        builder
            .Property(d => d.Active)
            .HasDefaultValue(true);

        builder
            .Property(d => d.Priority)
            .HasDefaultValue(0);
    }
}

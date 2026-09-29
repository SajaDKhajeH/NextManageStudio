using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ItemConfig : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> entity)
    {
        entity.SetBaseEntityConfig();

        entity
            .Property(d => d.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity
            .Property(d => d.Active)
            .HasDefaultValue(true);

        entity
            .Property(d => d.Priority)
            .HasDefaultValue(0);

        entity.Property(x => x.Color)
            .HasMaxLength(8);
        
        entity.Property(x => x.Desc)
            .IsRequired(false)
            .HasMaxLength(4000);

        entity
            .HasOne(d => d.Category)
            .WithMany(dt => dt.Items)
            .HasForeignKey(d => d.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);

        // Existing self-reference (checklist sub-items) maps to the convention shadow FK "ItemId".
        // Configure it explicitly so the new Parent/DefaultProjectType relations below don't get
        // paired with SubItems by convention.
        entity
            .HasMany(d => d.SubItems)
            .WithOne()
            .HasForeignKey("ItemId")
            .OnDelete(DeleteBehavior.Restrict);

        // Hall -> Location
        entity
            .HasOne(d => d.Parent)
            .WithMany()
            .HasForeignKey(d => d.ParentId)
            .OnDelete(DeleteBehavior.NoAction);

        // Hall -> default Project Type
        entity
            .HasOne(d => d.DefaultProjectType)
            .WithMany()
            .HasForeignKey(d => d.DefaultProjectTypeId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

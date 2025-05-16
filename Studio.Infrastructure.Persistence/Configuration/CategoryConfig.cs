using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Configuration;

public class CategoryConfig : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> entity)
    {

        entity.Property(e => e.Id)
           .ValueGeneratedNever();

        entity.Property(c => c.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity.HasData(CategorySeed.Get());
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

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

        entity.HasData(
            new Category { Id = 6, Title = "نحوه آشنایی" },
            new Category { Id = 10, Title = "موضوع عکاسی" },
            new Category { Id = 12, Title = " بیمارستان محل تولد" },
            new Category { Id = 13, Title = "نوع هزینه" },
            new Category { Id = 15, Title = "لوکیشن" }
            );
    }
}

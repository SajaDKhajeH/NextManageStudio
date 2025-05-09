using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

internal class ProductGroupConfig : IEntityTypeConfiguration<ProductGroup>
{
    public void Configure(EntityTypeBuilder<ProductGroup> builder)
    {
        builder.HasKey(pg => pg.Id);

        builder.Property(pg => pg.Title)
        .HasMaxLength(1001)
        .IsRequired();

        builder.Property(pg => pg.Desc)
        .HasMaxLength(1001);

        builder.Property(pg => pg.Active)
        .HasDefaultValue(true);


        builder.HasData(
            new ProductGroup { Id = 4, Title = "شاسی", Active = true, CreatedBy = Guid.Empty, CreationTime = DateTime.Parse("2024-12-02T22:16:01.913"), Deleted = false, Desc = null },
            new ProductGroup { Id = 5, Title = "قاب", Active = true, CreatedBy = Guid.Empty, CreationTime = DateTime.Parse("2024-12-02T22:16:07.803"), Deleted = false, Desc = null },
            new ProductGroup { Id = 6, Title = "چاپ", Active = true, CreatedBy = Guid.Empty, CreationTime = DateTime.Parse("2024-12-02T22:16:15.430"), Deleted = false, Desc = null },
            new ProductGroup { Id = 7, Title = "آلبوم", Active = true, CreatedBy = Guid.Empty, CreationTime = DateTime.Parse("2024-12-17T10:12:18.200"), Deleted = false, Desc = null },
            new ProductGroup { Id = 8, Title = "ترکیبی", Active = true, CreatedBy = Guid.Empty, CreationTime = DateTime.Parse("2024-12-17T10:12:24.717"), Deleted = false, Desc = null },
            new ProductGroup { Id = 9, Title = "فایل ادیت شده", Active = true, CreatedBy = Guid.Empty, CreationTime = DateTime.Parse("2024-12-22T12:10:47.947"), Deleted = false, Desc = null }
            );
    }
}

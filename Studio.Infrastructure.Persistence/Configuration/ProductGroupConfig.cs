using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Configuration;

internal class ProductGroupConfig : IEntityTypeConfiguration<ProductGroup>
{
    public void Configure(EntityTypeBuilder<ProductGroup> entity)
    {
        entity.SetBaseEntityConfig();
        entity.HasKey(pg => pg.Id);

        entity.Property(pg => pg.Title)
        .HasMaxLength(1001)
        .IsRequired();

        entity.Property(pg => pg.Description)
        .HasMaxLength(4000);

        entity.Property(pg => pg.Active)
        .HasDefaultValue(true);


        entity.HasData(ProductGroupSeed.Get());
    }
}

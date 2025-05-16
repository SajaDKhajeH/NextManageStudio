using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Permissions;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Configuration.Permissions;

public class PageConfig : IEntityTypeConfiguration<Page>
{
    public void Configure(EntityTypeBuilder<Page> entity)
    {
        entity.HasKey(p => p.Id);

        entity.Property(p => p.Title)
        .HasMaxLength(110)
        .IsRequired();

        entity.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(110);

        entity.Property(p => p.Priority)
        .IsRequired();

        entity.Property(p => p.ShowOnMenu)
        .HasDefaultValue(true);

        entity.HasData(PageSeed.Get());
    }
}

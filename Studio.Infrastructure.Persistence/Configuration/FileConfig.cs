using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class FileConfig : IEntityTypeConfiguration<Domain.Entities.File>
{
    public void Configure(EntityTypeBuilder<Domain.Entities.File> entity)
    {
        entity.SetBaseEntityConfig();

        entity
            .Property(d => d.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity
            .Property(d => d.Path)
            .HasMaxLength(2000)
            .IsRequired();

        entity
            .Property(d => d.Extention)
            .HasMaxLength(5)
            .IsRequired();

        entity.Property(x => x.IsUploaded)
            .IsRequired()
            .HasDefaultValue(false);
    }
}
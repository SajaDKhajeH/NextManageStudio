using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectStatusConfig : IEntityTypeConfiguration<ProjectStatus>
{
    public void Configure(EntityTypeBuilder<ProjectStatus> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.Color)
            .HasMaxLength(8)
            .HasDefaultValue("#808080")
            .IsRequired();

        entity.Property(x => x.Description)
            .HasMaxLength(4000)
            .IsRequired();
    }
}

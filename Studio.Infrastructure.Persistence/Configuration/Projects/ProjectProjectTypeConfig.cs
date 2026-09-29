using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectProjectTypeConfig : IEntityTypeConfiguration<ProjectProjectType>
{
    public void Configure(EntityTypeBuilder<ProjectProjectType> entity)
    {
        entity.SetCreatableEntityConfig();

        entity.HasIndex(x => new { x.ProjectId, x.ProjectTypeId })
            .IsUnique();

        entity.HasOne(x => x.Project)
            .WithMany(p => p.ProjectProjectTypes)
            .HasForeignKey(x => x.ProjectId)
            .HasConstraintName("FK_ProjectProjectType_Project_ProjectId")
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.ProjectType)
            .WithMany()
            .HasForeignKey(x => x.ProjectTypeId)
            .HasConstraintName("FK_ProjectProjectType_Item_ProjectTypeId")
            .OnDelete(DeleteBehavior.NoAction);
    }
}

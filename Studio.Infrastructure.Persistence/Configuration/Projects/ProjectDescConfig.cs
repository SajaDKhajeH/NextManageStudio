using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectDescConfig : IEntityTypeConfiguration<ProjectDesc>
{
    public void Configure(EntityTypeBuilder<ProjectDesc> entity)
    {
        entity.SetCreatableEntityConfig();

        entity.Property(x => x.Desc)
            .HasMaxLength(4000)
            .IsRequired();

        entity.HasOne(x => x.Project)
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .HasConstraintName("FK_ProjectDesc_Project_ProjectId")
            .OnDelete(DeleteBehavior.Cascade);
    }
}

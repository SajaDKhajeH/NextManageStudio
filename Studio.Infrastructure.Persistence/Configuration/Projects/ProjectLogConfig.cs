using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectLogConfig : IEntityTypeConfiguration<ProjectLog>
{
    public void Configure(EntityTypeBuilder<ProjectLog> entity)
    {
        entity.SetCreatableEntityConfig();

        entity.Property(e => e.TenantId)
            .HasColumnType("int")
            .IsRequired();

        entity.Property(x => x.Text)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(x => x.Action)
            .HasMaxLength(127)
            .IsRequired();

        entity.HasOne(x => x.Project)
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .HasConstraintName("FK_ProjectLog_Project_ProjectId")
            .OnDelete(DeleteBehavior.Cascade);
    }
}

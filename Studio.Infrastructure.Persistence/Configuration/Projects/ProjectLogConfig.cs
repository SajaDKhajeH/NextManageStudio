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

        entity.Property(p => p.LogType)
            .HasConversion<byte>()
            .IsRequired();

        // Serves the FK and makes "last activity per project" (MAX(CreationTime) per ProjectId, used for
        // sorting the project list) a single index seek instead of key lookups over the whole log (MAJ-05).
        entity.HasIndex(x => new { x.ProjectId, x.CreationTime });
        // "last activity" sort of the project board: latest log per project of one tenant.
        entity.HasIndex(x => new { x.TenantId, x.ProjectId, x.CreationTime });
    }
}

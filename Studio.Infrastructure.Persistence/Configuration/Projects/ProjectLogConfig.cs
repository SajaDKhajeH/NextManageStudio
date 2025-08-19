using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectLogConfig : IEntityTypeConfiguration<ProjectLog>
{
    public void Configure(EntityTypeBuilder<ProjectLog> entity)
    {
        entity.HasKey(x => x.Id);

        entity.Property(e => e.TenantId)
            .HasColumnType("int")
            .IsRequired();

        entity.Property(e => e.CreationTime)
            .HasColumnType("datetime2(0)")
            .HasDefaultValueSql("GETDATE()")
            .IsRequired();

        entity.Property(e => e.CreatedById)
            .IsRequired();

        entity.Property(x => x.Text)
            .IsRequired();

        entity.Property(x => x.Action)
            .HasMaxLength(127)
            .IsRequired();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectReturnConfig : IEntityTypeConfiguration<ProjectReturn>
{
    public void Configure(EntityTypeBuilder<ProjectReturn> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.Property(x => x.Kind).HasConversion<byte>().HasColumnType("tinyint");
        entity.Property(x => x.FromTitle).HasMaxLength(200).IsRequired();
        entity.Property(x => x.ToTitle).HasMaxLength(200).IsRequired();
        entity.Property(x => x.Reason).HasMaxLength(ProjectReturn.ReasonMaxLength).IsRequired();
        entity.Property(x => x.AtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.EndedAtUtc).HasColumnType("datetime2(0)");
        // From/To point to a status or to a step, depending on Kind: history without a foreign key, like ProductionTransition.
        entity.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(x => new { x.TenantId, x.ProjectId, x.Kind });
    }
}

public class ProjectCorrectionConfig : IEntityTypeConfiguration<ProjectCorrection>
{
    public void Configure(EntityTypeBuilder<ProjectCorrection> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.Property(x => x.Work).HasConversion<byte>().HasColumnType("tinyint");
        entity.Property(x => x.DoneAtUtc).HasColumnType("datetime2(0)");
        entity.HasOne(x => x.ProjectReturn).WithMany(x => x.Corrections).HasForeignKey(x => x.ProjectReturnId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(x => new { x.TenantId, x.Work }).HasFilter("[DoneAtUtc] IS NULL").HasDatabaseName("IX_ProjectCorrection_Open");
    }
}

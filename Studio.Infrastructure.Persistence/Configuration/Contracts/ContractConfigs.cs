using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Contracts;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Contracts;

public class ContractTemplateConfig : IEntityTypeConfiguration<ContractTemplate>
{
    public void Configure(EntityTypeBuilder<ContractTemplate> entity)
    {
        entity.SetBaseEntityConfig();
        entity.ToTable("ContractTemplates");
        entity.Property(x => x.Title).HasMaxLength(120).IsRequired();
        entity.HasOne(x => x.CurrentVersion).WithMany().HasForeignKey(x => x.CurrentVersionId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(x => new { x.TenantId, x.IsActive });
    }
}

public class ContractTemplateProjectTypeConfig : IEntityTypeConfiguration<ContractTemplateProjectType>
{
    public void Configure(EntityTypeBuilder<ContractTemplateProjectType> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.ToTable("ContractTemplateProjectTypes");
        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();
        entity.HasIndex(x => new { x.TemplateId, x.ProjectTypeId }).IsUnique();
        entity.HasOne(x => x.Template).WithMany(x => x.ProjectTypes).HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne(x => x.ProjectType).WithMany().HasForeignKey(x => x.ProjectTypeId).OnDelete(DeleteBehavior.NoAction);
    }
}

public class ContractTemplateVersionConfig : IEntityTypeConfiguration<ContractTemplateVersion>
{
    public void Configure(EntityTypeBuilder<ContractTemplateVersion> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.ToTable("ContractTemplateVersions");
        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();
        entity.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        entity.Property(x => x.OriginalFile).IsRequired();
        entity.Property(x => x.TaggedFile).IsRequired();
        entity.Property(x => x.AnalysisJson).IsRequired();
        entity.Property(x => x.InvoicePlacement).HasMaxLength(10);
        entity.HasIndex(x => new { x.TemplateId, x.VersionNo }).IsUnique();
        entity.HasOne(x => x.Template).WithMany(x => x.Versions).HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.NoAction);
    }
}

public class ContractTemplateFieldConfig : IEntityTypeConfiguration<ContractTemplateField>
{
    public void Configure(EntityTypeBuilder<ContractTemplateField> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.ToTable("ContractTemplateFields");
        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();
        entity.Property(x => x.SlotId).HasMaxLength(40).IsRequired();
        entity.Property(x => x.Mode).HasMaxLength(10).IsRequired();
        entity.Property(x => x.FieldKey).HasMaxLength(120);
        entity.Property(x => x.Format).HasMaxLength(20);
        entity.Property(x => x.ManualTag).HasMaxLength(80);
        entity.Property(x => x.ManualLabel).HasMaxLength(120);
        entity.Property(x => x.ManualDefault).HasMaxLength(500);
        entity.HasIndex(x => new { x.VersionId, x.SlotId }).IsUnique();
        entity.HasOne(x => x.Version).WithMany(x => x.Fields).HasForeignKey(x => x.VersionId).OnDelete(DeleteBehavior.NoAction);
    }
}

public class ContractManualValueConfig : IEntityTypeConfiguration<ContractManualValue>
{
    public void Configure(EntityTypeBuilder<ContractManualValue> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.ToTable("ContractManualValues");
        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();
        entity.Property(x => x.Tag).HasMaxLength(80).IsRequired();
        entity.Property(x => x.Value).HasMaxLength(1000);
        entity.Property(x => x.UpdatedAt).HasColumnType("datetime2(0)");
        entity.HasIndex(x => new { x.TenantId, x.ProjectId, x.Tag }).IsUnique();
    }
}

public class ContractPrintLogConfig : IEntityTypeConfiguration<ContractPrintLog>
{
    public void Configure(EntityTypeBuilder<ContractPrintLog> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.ToTable("ContractPrintLogs");
        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();
        entity.Property(x => x.Format).HasMaxLength(5).IsRequired();
        entity.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        entity.Property(x => x.FileData).IsRequired();
        entity.HasIndex(x => new { x.TenantId, x.ProjectId });
        entity.HasOne(x => x.Version).WithMany().HasForeignKey(x => x.VersionId).OnDelete(DeleteBehavior.NoAction);
    }
}

public class ContractAnalysisSessionConfig : IEntityTypeConfiguration<ContractAnalysisSession>
{
    public void Configure(EntityTypeBuilder<ContractAnalysisSession> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.ToTable("ContractAnalysisSessions");
        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();
        entity.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        entity.Property(x => x.Content).IsRequired();
        entity.HasIndex(x => x.AnalysisId).IsUnique();
    }
}

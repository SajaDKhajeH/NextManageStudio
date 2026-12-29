using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;

namespace Studio.Infrastructure.Persistence.Configuration;

public class TenantStorageConfig : IEntityTypeConfiguration<TenantStorage>
{
    public void Configure(EntityTypeBuilder<TenantStorage> entity)
    {
        entity.ToTable("TenantStorage");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Host).HasMaxLength(TenantStorage.HostMaxLength).IsRequired();
        entity.Property(x => x.UserName).HasMaxLength(TenantStorage.UserNameMaxLength).IsRequired();
        entity.Property(x => x.PasswordProtected).HasMaxLength(2000).IsRequired();
        entity.Property(x => x.Folder).HasMaxLength(TenantStorage.FolderMaxLength).IsRequired();
        entity.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)");
        entity.HasIndex(x => x.TenantId).IsUnique();
        // Two studios never share an account: whoever has its password would see the other's photos.
        entity.HasIndex(x => new { x.Host, x.UserName }).IsUnique();
    }
}

public class ProjectPhotoFileConfig : IEntityTypeConfiguration<ProjectPhotoFile>
{
    public void Configure(EntityTypeBuilder<ProjectPhotoFile> entity)
    {
        entity.ToTable("ProjectPhotoFile");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Code).HasMaxLength(ProjectPhotoFile.CodeMaxLength).IsRequired();
        entity.Property(x => x.CustomerNote).HasMaxLength(ProjectPhotoFile.NoteMaxLength);
        entity.Property(x => x.ReservedAtUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.UploadedAtUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.DecidedAtUtc).HasColumnType("datetime2(3)");
        entity.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(x => new { x.TenantId, x.ProjectId, x.Code }).IsUnique();
    }
}

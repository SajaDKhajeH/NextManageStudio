using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectFileConfig : IEntityTypeConfiguration<ProjectFile>
{
    public void Configure(EntityTypeBuilder<ProjectFile> entity)
    {
        entity.SetCreatableEntityConfig();

        entity.Property(x => x.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.Description)
            .HasMaxLength(4000)
            .IsRequired();

        entity.HasOne(x => x.Project)
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .HasConstraintName("FK_ProjectFile_Project_ProjectId")
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.File)
            .WithMany()
            .HasForeignKey(x => x.FileId)
            .HasConstraintName("FK_ProjectFile_File_FileId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.Worker)
            .WithMany()
            .HasForeignKey(x => x.WorkerId)
            .HasConstraintName("FK_ProjectFile_User_WorkerId")
            .OnDelete(DeleteBehavior.NoAction);

    }
}
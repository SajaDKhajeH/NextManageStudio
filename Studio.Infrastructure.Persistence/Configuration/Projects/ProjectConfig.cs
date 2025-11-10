using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectConfig : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> entity)
    {
        entity.SetBaseEntityConfig();
        
        entity.Property(x => x.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.PicturesDirectory)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(x => x.VideosDirectory)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(x => x.StartDate)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.EndDate)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired(false);

        entity.Property(e => e.StartDateMiladi)
            .HasColumnType("datetime2(0)")
            .HasDefaultValueSql("GETDATE()")
            .IsRequired();

        entity.Property(e => e.EndDateMiladi)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        entity.Property(e => e.LastStepChangeTime)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        entity.Property(e => e.HasContract)
        .IsRequired()
        .HasDefaultValue(false);

        entity.Property(e => e.ContractDate)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired(false);

        entity.Property(x => x.ContractFileUrl)
            .HasMaxLength(2000)
            .IsRequired(false);

        entity.HasOne(x => x.Status)
            .WithMany()
            .HasForeignKey(x => x.StatusId)
            .HasConstraintName("FK_Project_ProjectStatus_StatusId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.ProjectType)
            .WithMany()
            .HasForeignKey(x => x.ProjectTypeId)
            .HasConstraintName("FK_Project_Item_ProjectTypeId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.Family)
            .WithMany()
            .HasForeignKey(x => x.FamilyId)
            .HasConstraintName("FK_Project_Family_FamilyId")
            .OnDelete(DeleteBehavior.NoAction);

    }
}

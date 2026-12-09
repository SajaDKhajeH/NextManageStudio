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

        entity.HasIndex(p => new { p.Code, p.TenantId }, "IX_Project_Code_TenantId")
            .IsUnique()
            .HasFilter("[Deleted] = 0 AND [Code] IS NOT NULL");

        entity.Property(x => x.Title)
            .HasMaxLength(255)
            .IsRequired(false);


        entity.Property(x => x.Description)
            .HasMaxLength(4000)
            .IsRequired(false);

        entity.Property(x => x.Code)
            .HasMaxLength(32)
            .IsRequired(false);

        // Unique index on Code and TenantId
        entity.HasIndex(x => new { x.Code, x.TenantId })
            .IsUnique()
            .HasFilter("[Deleted] = 0 AND [Code] IS NOT NULL");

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

        entity.Property(x => x.ContractNumber)
            .HasMaxLength(110)
            .IsRequired(false);

        entity.Property(x => x.ContractFileUrl)
            .HasMaxLength(2000)
            .IsRequired(false);

        // Project board: each column is "this tenant + status, newest first, top N".
        entity.HasIndex(x => new { x.TenantId, x.StatusId, x.CreationTime })
            .HasFilter("[Deleted] = 0");

        entity.HasOne(x => x.Status)
            .WithMany()
            .HasForeignKey(x => x.StatusId)
            .HasConstraintName("FK_Project_ProjectStatus_StatusId")
            .OnDelete(DeleteBehavior.NoAction);

        //entity.HasOne(x => x.ProjectType)
        //    .WithMany()
        //    .HasForeignKey(x => x.ProjectTypeId)
        //    .HasConstraintName("FK_Project_Item_ProjectTypeId")
        //    .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.Family)
            .WithMany()
            .HasForeignKey(x => x.FamilyId)
            .HasConstraintName("FK_Project_Family_FamilyId")
            .OnDelete(DeleteBehavior.NoAction);

    }
}

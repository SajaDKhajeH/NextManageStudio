using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectCheckListItemConfig : IEntityTypeConfiguration<ProjectCheckListItem>
{
    public void Configure(EntityTypeBuilder<ProjectCheckListItem> entity)
    {
        // SEC-D02: tenant-owned (BaseTenantEntity) — creation info + TenantId, filtered in StudioDbContext.QueryFilters.
        entity.SetCreatableEntityConfig();

        entity.Property(e => e.TenantId)
            .HasColumnType("int")
            .IsRequired();

        entity.Property(x => x.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.Description)
            .HasMaxLength(4000)
            .IsRequired(false);

        entity.Property(e => e.DoneTime)
         .HasColumnType("datetime2(0)")
         .IsRequired(false);

        entity.Property(e => e.DoneById)
            .IsRequired(false);

        entity.Property(e => e.ParentId)
            .IsRequired();

        entity.Property(e => e.ItemId)
            .IsRequired();

        entity.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .HasConstraintName("FK_ProjectCheckListItem_Item_ItemId")
            .OnDelete(DeleteBehavior.NoAction);
        
        entity.HasIndex(e => new { e.ProjectId, e.ItemId })
            .IsUnique()
            .HasDatabaseName("IX_ProjectCheckListItem_ProjectId_ItemId");

        // Checklist of one project for one step (ChangeProjectWorkerStep / WorkerCheckListDone).
        entity.HasIndex(e => new { e.ProjectId, e.ParentId })
            .HasDatabaseName("IX_ProjectCheckListItem_ProjectId_ParentId");

    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectCheckListItemConfig : IEntityTypeConfiguration<ProjectCheckListItem>
{
    public void Configure(EntityTypeBuilder<ProjectCheckListItem> entity)
    {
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

        entity.HasOne(x => x.Project)
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .HasConstraintName("FK_ProjectCheckListItem_Project_ProjectId")
            .OnDelete(DeleteBehavior.Cascade);
    }
}

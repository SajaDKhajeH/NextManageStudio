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

        entity.Property(e => e.CreationTime)
         .HasColumnType("datetime2(0)")
         .HasDefaultValueSql("GETDATE()")
         .IsRequired();

        entity.Property(e => e.CreatedById)
            .IsRequired();

        entity.Property(e => e.ProjectId)
            .IsRequired();

        entity.Property(e => e.ItemId)
            .IsRequired();
    }
}

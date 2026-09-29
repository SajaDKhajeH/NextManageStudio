using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Tags;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Tags;

public class ProjectTagConfig : IEntityTypeConfiguration<ProjectTag>
{
    public void Configure(EntityTypeBuilder<ProjectTag> entity)
    {
        entity.SetCreatableEntityConfig();

        entity.Property(x => x.TenantId)
            .HasColumnType("int")
            .IsRequired();

        entity.HasIndex(x => new { x.ProjectId, x.TagId })
            .IsUnique();

        entity.HasOne(x => x.Project)
            .WithMany(x => x.ProjectTags)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.Tag)
            .WithMany(x => x.ProjectTags)
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Tags;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Tags;

public class TagGroupConfig : IEntityTypeConfiguration<TagGroup>
{
    public void Configure(EntityTypeBuilder<TagGroup> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.Color)
            .HasMaxLength(8)
            .IsRequired(false);

        entity.Property(x => x.Priority)
            .HasDefaultValue((short)0);

        entity.Property(x => x.TagGroupType)
            .HasDefaultValue(TagGroupTypes.Project);

        entity.HasMany(x => x.Tags)
            .WithOne(x => x.Group)
            .HasForeignKey(x => x.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

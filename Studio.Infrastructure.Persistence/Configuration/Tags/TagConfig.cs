using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Tags;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Tags;

public class TagConfig : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.Priority)
            .HasDefaultValue((short)0);

        entity.HasOne(x => x.Group)
            .WithMany(x => x.Tags)
            .HasForeignKey(x => x.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

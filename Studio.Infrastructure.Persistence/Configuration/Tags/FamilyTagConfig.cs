using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Tags;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Tags;

public class FamilyTagConfig : IEntityTypeConfiguration<FamilyTag>
{
    public void Configure(EntityTypeBuilder<FamilyTag> entity)
    {
        entity.SetCreatableEntityConfig();

        entity.Property(x => x.TenantId)
            .HasColumnType("int")
            .IsRequired();

        entity.HasIndex(x => new { x.FamilyId, x.TagId })
            .IsUnique();

        entity.HasOne(x => x.Family)
            .WithMany(x => x.FamilyTags)
            .HasForeignKey(x => x.FamilyId)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.Tag)
            .WithMany(x => x.FamilyTags)
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectVideoConfig : IEntityTypeConfiguration<ProjectVideo>
{
    public void Configure(EntityTypeBuilder<ProjectVideo> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Title)
          .HasMaxLength(512)
          .IsRequired(true);

        entity.Property(x => x.Description)
            .HasMaxLength(4000)
            .IsRequired(false);

        entity.Property(x => x.DeliveryDate)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired(false);



        entity.HasOne(x => x.ProjectTime)
            .WithMany(x => x.Videos)
            .HasForeignKey(x => x.ProjectTimeId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        entity.HasOne(x => x.ClipItem)
            .WithMany()
            .HasForeignKey(x => x.ClipTypeId)
            .OnDelete(DeleteBehavior.SetNull)
            .IsRequired(false);

        entity.HasOne(x => x.Editor)
            .WithMany()
            .HasForeignKey(x => x.EditorId)
            .OnDelete(DeleteBehavior.SetNull)
            .IsRequired(false);
    }
}
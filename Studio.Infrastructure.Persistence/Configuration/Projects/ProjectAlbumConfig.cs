using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectAlbumConfig : IEntityTypeConfiguration<ProjectAlbum>
{
    public void Configure(EntityTypeBuilder<ProjectAlbum> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Description)
            .HasMaxLength(1000)
            .IsRequired(false);

        entity.Property(x => x.DeliveryDate)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired(false);


        entity.HasOne(x => x.ProjectTime)
            .WithMany(x => x.Albums)
            .HasForeignKey(x => x.ProjectTimeId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        entity.HasOne(x => x.Designer)
            .WithMany()
            .HasForeignKey(x => x.DesignerId)
            .OnDelete(DeleteBehavior.SetNull)
            .IsRequired(false);

        entity.HasOne(x => x.Size)
            .WithMany()
            .HasForeignKey(x => x.SizeId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        entity.HasOne(x => x.Type)
            .WithMany()
            .HasForeignKey(x => x.TypeId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);
    }
}
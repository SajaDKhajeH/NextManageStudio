using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectPhotoConfig : IEntityTypeConfiguration<ProjectPhoto>
{
    public void Configure(EntityTypeBuilder<ProjectPhoto> entity)
    {
        entity.SetBaseEntityConfig();


        entity.Property(x => x.DesignerDescription)
          .HasMaxLength(4000)
          .IsRequired(false);

        entity.Property(x => x.SheetUrl)
            .HasMaxLength(2000)
            .IsRequired(false);

        entity.Property(x => x.DeliveryDate)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired(false);

        entity.Property(x => x.Codes)
            .IsRequired(false);


        entity.HasOne(x => x.ProjectTime)
            .WithMany(x => x.Photos)
            .HasForeignKey(x => x.ProjectTimeId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        entity.HasOne(x => x.Designer)
            .WithMany()
            .HasForeignKey(x => x.DesignerId)
            .OnDelete(DeleteBehavior.SetNull)
            .IsRequired(false);
    }
}
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectEquipmentConfig : IEntityTypeConfiguration<ProjectEquipment>
{
    public void Configure(EntityTypeBuilder<ProjectEquipment> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Description)
            .HasMaxLength(4000)
            .IsRequired();

        entity.ComplexProperty(e => e.Cost, costBuilder =>
        {
            costBuilder.IsRequired();

            costBuilder.Property(m => m.Amount)
                       .HasColumnName("Cost_Amount")
                       .HasPrecision(18, 2)
                       .IsRequired();

            costBuilder.Property(m => m.IsToman)
                       .HasColumnName("Cost_IsToman")
                       .IsRequired();
        });
    }
}
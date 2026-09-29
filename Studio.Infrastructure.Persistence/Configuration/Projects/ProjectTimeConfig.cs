using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectTimeConfig : IEntityTypeConfiguration<ProjectTime>
{
    public void Configure(EntityTypeBuilder<ProjectTime> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Date)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired();

        entity.ComplexProperty(e => e.LocationRentalCost, costBuilder =>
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

        entity.Property(x => x.Time)
            .HasColumnType("time(0)")
            .IsRequired(false);


        entity.HasIndex(x => new { x.Date, x.Time, x.LocationId, x.HallId, x.ProjectId, x.TenantId })
            .IsUnique()
            .HasFilter("[Deleted] = 0");

        entity.HasOne(x => x.Project)
            .WithMany(p => p.ProjectTimes)
            .HasForeignKey(x => x.ProjectId)
            .HasConstraintName("FK_ProjectTime_Project_ProjectId")
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.Location)
            .WithMany()
            .HasForeignKey(x => x.LocationId)
            .HasConstraintName("FK_ProjectTime_Item_LocationId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.Hall)
            .WithMany()
            .HasForeignKey(x => x.HallId)
            .HasConstraintName("FK_ProjectTime_Item_HallId")
            .OnDelete(DeleteBehavior.NoAction);
    }
}

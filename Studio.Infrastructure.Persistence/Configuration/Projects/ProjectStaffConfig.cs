using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectStaffConfig : IEntityTypeConfiguration<ProjectStaff>
{
    public void Configure(EntityTypeBuilder<ProjectStaff> entity)
    {
        entity.SetBaseEntityConfig();

        entity.ComplexProperty(e => e.Fee, costBuilder =>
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

        entity.HasOne(x => x.ProjectTime)
            .WithMany(x => x.Staffs)
            .HasForeignKey(x => x.ProjectTimeId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
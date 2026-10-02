using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.ShiftSchedules;

namespace Studio.Infrastructure.Persistence.Configuration.StudioWorkDays;

public class StudioWorkShiftConfiguration : IEntityTypeConfiguration<StudioWorkShift>
{
    public void Configure(EntityTypeBuilder<StudioWorkShift> entity)
    {
        entity.HasKey(e => e.Id);

        entity.HasMany(x => x.Staffs)
               .WithOne(x => x.StudioWorkShift)
               .HasForeignKey(x => x.StudioWorkShiftId)
               .OnDelete(DeleteBehavior.ClientCascade);
    }
}
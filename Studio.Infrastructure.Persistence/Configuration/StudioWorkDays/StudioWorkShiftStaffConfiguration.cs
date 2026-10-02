using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.ShiftSchedules;

namespace Studio.Infrastructure.Persistence.Configuration.StudioWorkDays;

public class StudioWorkShiftStaffConfiguration : IEntityTypeConfiguration<StudioWorkShiftStaff>
{
    public void Configure(EntityTypeBuilder<StudioWorkShiftStaff> entity)
    {
        entity.HasKey(e => e.Id);
    }
}

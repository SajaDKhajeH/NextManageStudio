using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.ShiftSchedules;

namespace Studio.Infrastructure.Persistence.Configuration.StudioWorkDays;

public class StudioWorkDayConfiguration : IEntityTypeConfiguration<StudioWorkDay>
{
    public void Configure(EntityTypeBuilder<StudioWorkDay> entity)
    {
        entity.HasKey(e => e.Id);

        entity.HasIndex(x => new { x.HallId, x.Year, x.Month, x.Day }).IsUnique();

        entity.HasOne(x => x.Hall)
            .WithMany()
            .HasForeignKey(x => x.HallId)
            .HasConstraintName("FK_StudioWorkDay_Item_HallId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasMany(x => x.Shifts)
             .WithOne(x => x.StudioWorkDay)
             .HasForeignKey(x => x.StudioWorkDayId)
             .OnDelete(DeleteBehavior.Cascade);
    }
}
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ScheduleConfig : IEntityTypeConfiguration<Schedule>
{
    public void Configure(EntityTypeBuilder<Schedule> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Date)
            .HasMaxLength(10)
            .IsFixedLength(true)
            .IsUnicode(false)
            .IsRequired(false);

        entity.Property(e => e.Time)
            .HasColumnType("time(0)")
            .IsRequired(false);

        entity.Property(e => e.MiladiDate)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        entity.Property(e => e.CancelTime)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        entity.Property(x => x.Description)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(x => x.CancelDesc)
            .HasMaxLength(4000)
            .IsRequired(false);

        entity.Property(x => x.EndTime)
               .HasComputedColumnSql("CAST(DATEADD(minute, [Duration], CAST('1900-01-01' AS datetime) + CAST([Time] AS datetime)) AS time)");

        entity.HasOne(x => x.Family)
            .WithMany()
            .HasForeignKey(x => x.FamilyId)
            .HasConstraintName("FK_Schedule_Family_FamilyId")
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.PhotoTopic)
            .WithMany()
            .HasForeignKey(x => x.PhotoTopicId)
            .HasConstraintName("FK_Schedule_Item_PhotoTopicId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.BookingMethod)
            .WithMany()
            .HasForeignKey(x => x.BookingMethodId)
            .HasConstraintName("FK_Schedule_Item_BookingMethodId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.ReservationPersonnelId)
            .HasConstraintName("FK_Schedule_User_ReservationPersonnelId")
            .OnDelete(DeleteBehavior.NoAction);
    }
}

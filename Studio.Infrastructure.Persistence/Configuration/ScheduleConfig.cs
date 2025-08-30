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
        entity.HasKey(p => p.Id);

        entity.Property(e => e.Time)
            .HasColumnType("time(0)")
            .IsRequired(false);

        entity.Property(e => e.MiladiDate)
            .HasColumnType("datetime2(0)")
            .IsRequired();

    }
}

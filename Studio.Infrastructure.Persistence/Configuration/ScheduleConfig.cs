using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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
            .IsRequired();

        entity.Property(e => e.MiladiDate)
            .HasColumnType("datetime2(0)")
            .IsRequired();

    }
}

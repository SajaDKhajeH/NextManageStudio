using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class HolidayConfig : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> entity)
    {
        entity.SetBaseEntityConfig();

        entity
            .Property(d => d.Date)
            .HasMaxLength(10)
            .IsRequired();

        entity
            .Property(d => d.Description)
            .HasMaxLength(255)
            .IsRequired(false);
    }
}

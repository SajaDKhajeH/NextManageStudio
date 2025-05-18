using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class CostConfig : IEntityTypeConfiguration<Cost>
{
    public void Configure(EntityTypeBuilder<Cost> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.ExpenseTypeId)
            .IsRequired();

        entity.Property(x => x.Price)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        entity.Property(x => x.Date)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.TrackingCode)
            .HasMaxLength(59);

        entity.Property(x => x.PayFromId)
            .IsRequired();

        entity.Property(x => x.PayToId)
            .IsRequired();

        entity.Property(x => x.Description)
            .HasMaxLength(4000);
    }
}
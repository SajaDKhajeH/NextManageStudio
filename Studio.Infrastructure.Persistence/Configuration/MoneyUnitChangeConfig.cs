using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class MoneyUnitChangeConfig : IEntityTypeConfiguration<MoneyUnitChange>
{
    public void Configure(EntityTypeBuilder<MoneyUnitChange> entity)
    {
        entity.ToTable("MoneyUnitChange");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.ChangedBy).HasMaxLength(MoneyUnitChange.AdminMaxLength);
        entity.Property(x => x.ConvertedBy).HasMaxLength(MoneyUnitChange.AdminMaxLength);
        entity.Property(x => x.ChangedAtUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.ConvertedAtUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.UndoneAtUtc).HasColumnType("datetime2(3)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => new { x.TenantId, x.Id });
    }
}

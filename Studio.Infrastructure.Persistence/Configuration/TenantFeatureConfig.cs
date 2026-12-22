using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class TenantFeatureConfig : IEntityTypeConfiguration<TenantFeature>
{
    public void Configure(EntityTypeBuilder<TenantFeature> entity)
    {
        entity.ToTable("TenantFeature");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Key).HasMaxLength(50).IsUnicode(false).IsRequired();
        entity.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => new { x.TenantId, x.Key }).IsUnique();
    }
}

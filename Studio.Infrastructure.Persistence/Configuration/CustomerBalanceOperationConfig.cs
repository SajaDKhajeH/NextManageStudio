using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

/// <summary>See <see cref="CustomerBalanceOperation"/>.</summary>
public class CustomerBalanceOperationConfig : IEntityTypeConfiguration<CustomerBalanceOperation>
{
    public void Configure(EntityTypeBuilder<CustomerBalanceOperation> entity)
    {
        entity.SetBaseEntityConfig();
        entity.Property(x => x.Kind).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Key).HasMaxLength(100).IsRequired();
        entity.Property(x => x.PayloadHash).HasMaxLength(64).IsRequired();
        entity.Property(x => x.PayloadJson).HasColumnType("nvarchar(max)");
        entity.Property(x => x.ResultJson).HasColumnType("nvarchar(max)");
        entity.HasIndex(x => new { x.TenantId, x.Kind, x.Key }).IsUnique();
    }
}

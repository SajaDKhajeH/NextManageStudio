using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ImpersonationGrantConfig : IEntityTypeConfiguration<ImpersonationGrant>
{
    public void Configure(EntityTypeBuilder<ImpersonationGrant> entity)
    {
        entity.ToTable("ImpersonationGrant");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.CodeHash).HasMaxLength(UserSession.HashLength).IsRequired();
        entity.Property(x => x.PlatformUserName).HasMaxLength(ImpersonationGrant.UserNameMaxLength).IsRequired();
        entity.Property(x => x.Reason).HasMaxLength(ImpersonationGrant.ReasonMaxLength).IsRequired();
        entity.Property(x => x.Ip).HasMaxLength(UserSession.IpMaxLength);
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.CodeExpiresUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.ConsumedUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.EndedUtc).HasColumnType("datetime2(3)");
        entity.HasIndex(x => new { x.TenantId, x.CodeHash }).IsUnique();
        entity.HasIndex(x => new { x.TenantId, x.Sid });
    }
}

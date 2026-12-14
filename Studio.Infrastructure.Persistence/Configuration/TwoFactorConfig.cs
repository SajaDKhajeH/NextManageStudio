using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class UserTwoFactorConfig : IEntityTypeConfiguration<UserTwoFactor>
{
    public void Configure(EntityTypeBuilder<UserTwoFactor> entity)
    {
        entity.ToTable("UserTwoFactor");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Secret).HasMaxLength(UserTwoFactor.SecretMaxLength);
        entity.Property(x => x.PendingSecret).HasMaxLength(UserTwoFactor.SecretMaxLength);
        entity.Property(x => x.EnabledUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.GraceStartedUtc).HasColumnType("datetime2(3)");
        entity.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
    }
}

public class UserRecoveryCodeConfig : IEntityTypeConfiguration<UserRecoveryCode>
{
    public void Configure(EntityTypeBuilder<UserRecoveryCode> entity)
    {
        entity.ToTable("UserRecoveryCode");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.CodeHash).HasMaxLength(UserSession.HashLength).IsRequired();
        entity.Property(x => x.UsedUtc).HasColumnType("datetime2(3)");
        entity.HasIndex(x => new { x.TenantId, x.UserId, x.CodeHash });
    }
}

public class TrustedDeviceConfig : IEntityTypeConfiguration<TrustedDevice>
{
    public void Configure(EntityTypeBuilder<TrustedDevice> entity)
    {
        entity.ToTable("TrustedDevice");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.TokenHash).HasMaxLength(UserSession.HashLength).IsRequired();
        entity.Property(x => x.PasswordStamp).HasMaxLength(UserSession.HashLength).IsRequired();
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.ExpiresUtc).HasColumnType("datetime2(3)");
        entity.HasIndex(x => new { x.TenantId, x.UserId, x.TokenHash });
    }
}

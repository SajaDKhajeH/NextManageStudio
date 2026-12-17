using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class UserSessionConfig : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> entity)
    {
        entity.ToTable("UserSession");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.RefreshKeyHash).HasMaxLength(UserSession.HashLength).IsRequired();
        entity.Property(x => x.RefreshTokenHash).HasMaxLength(UserSession.HashLength).IsRequired();
        entity.Property(x => x.PreviousTokenHash).HasMaxLength(UserSession.HashLength);
        entity.Property(x => x.Ip).HasMaxLength(UserSession.IpMaxLength);
        entity.Property(x => x.UserAgent).HasMaxLength(UserSession.UserAgentMaxLength);
        entity.Property(x => x.RevokeReason).HasMaxLength(UserSession.RevokeReasonMaxLength);
        entity.Property(x => x.ImpersonatorUserName).HasMaxLength(UserSession.ImpersonatorMaxLength);
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.LastSeenUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.IdleExpiresUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.AbsoluteExpiresUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.RevokedUtc).HasColumnType("datetime2(3)");
        entity.HasIndex(x => new { x.TenantId, x.Sid }).IsUnique();
        entity.HasIndex(x => new { x.TenantId, x.RefreshKeyHash }).IsUnique();
        entity.HasIndex(x => new { x.TenantId, x.UserId });
    }
}

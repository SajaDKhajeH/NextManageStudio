using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class LoginThrottleConfig : IEntityTypeConfiguration<LoginThrottle>
{
    public void Configure(EntityTypeBuilder<LoginThrottle> entity)
    {
        // The table and column names are also used by the SQL in LoginThrottleStore.
        entity.ToTable("LoginThrottle");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.UserNameKey).HasMaxLength(LoginThrottle.UserNameKeyMaxLength).IsRequired();
        entity.Property(x => x.LastAttemptUtc).HasColumnType("datetime2(0)").IsRequired();
        entity.Property(x => x.BlockedUntilUtc).HasColumnType("datetime2(0)");
        entity.HasIndex(x => new { x.TenantId, x.UserNameKey }).IsUnique();
    }
}

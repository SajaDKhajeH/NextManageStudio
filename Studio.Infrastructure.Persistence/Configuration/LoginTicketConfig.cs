using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class LoginTicketConfig : IEntityTypeConfiguration<LoginTicket>
{
    public void Configure(EntityTypeBuilder<LoginTicket> entity)
    {
        entity.ToTable("LoginTicket");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.TokenHash).HasMaxLength(UserSession.HashLength).IsRequired();
        entity.Property(x => x.ExpiresUtc).HasColumnType("datetime2(3)");
        entity.HasIndex(x => new { x.TenantId, x.TokenHash }).IsUnique();
        entity.HasIndex(x => new { x.TenantId, x.UserId });
    }
}

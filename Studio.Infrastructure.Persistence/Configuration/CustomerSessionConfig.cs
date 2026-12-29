using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class CustomerSessionConfig : IEntityTypeConfiguration<CustomerSession>
{
    public void Configure(EntityTypeBuilder<CustomerSession> entity)
    {
        entity.ToTable("CustomerSession");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Mobile).HasMaxLength(CustomerSession.MobileMaxLength).IsUnicode(false).IsRequired();
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.ExpiresUtc).HasColumnType("datetime2(3)");
        entity.Property(x => x.RevokedUtc).HasColumnType("datetime2(3)");
        entity.HasIndex(x => new { x.TenantId, x.Sid }).IsUnique();
        entity.HasIndex(x => new { x.TenantId, x.PersonId });
    }
}

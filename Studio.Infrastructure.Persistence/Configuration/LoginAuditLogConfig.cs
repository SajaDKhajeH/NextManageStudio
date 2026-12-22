using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class LoginAuditLogConfig : IEntityTypeConfiguration<LoginAuditLog>
{
    public void Configure(EntityTypeBuilder<LoginAuditLog> entity)
    {
        entity.HasKey(x => x.Id);

        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();

        entity.Property(x => x.OccurredAtUtc).HasColumnType("datetime2(0)").IsRequired();
        entity.Property(x => x.Method).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Outcome).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Role).HasConversion<byte?>().HasColumnType("tinyint");
        entity.Property(x => x.EventType).HasConversion<byte?>().HasColumnType("tinyint");

        entity.Property(x => x.AttemptedIdentifier).HasMaxLength(LoginAuditLog.IdentifierMaxLength);
        entity.Property(x => x.IpAddress).HasMaxLength(LoginAuditLog.IpAddressMaxLength).IsUnicode(false);
        entity.Property(x => x.UserAgent).HasMaxLength(LoginAuditLog.UserAgentMaxLength);

        // Report access paths: newest first per tenant, then by user / outcome / source address within a period.
        entity.HasIndex(x => new { x.TenantId, x.OccurredAtUtc }).HasDatabaseName("IX_LoginAuditLog_Tenant_Time");
        entity.HasIndex(x => new { x.TenantId, x.UserId, x.OccurredAtUtc }).HasDatabaseName("IX_LoginAuditLog_Tenant_User_Time");
        entity.HasIndex(x => new { x.TenantId, x.Outcome, x.OccurredAtUtc }).HasDatabaseName("IX_LoginAuditLog_Tenant_Outcome_Time");
        entity.HasIndex(x => new { x.TenantId, x.IpAddress, x.OccurredAtUtc }).HasDatabaseName("IX_LoginAuditLog_Tenant_Ip_Time");
    }
}

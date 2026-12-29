using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Domain.Entities.StaffPay;

namespace Studio.Infrastructure.Persistence.Configuration;

public class StaffPaySettingsConfig : IEntityTypeConfiguration<StaffPaySettings>
{
    public void Configure(EntityTypeBuilder<StaffPaySettings> entity)
    {
        entity.ToTable("StaffPaySettings");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.StartDate).HasColumnType("char(10)").IsRequired();
        entity.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => x.TenantId).IsUnique().HasDatabaseName("UX_StaffPaySettings_Tenant");
    }
}

public class StaffPaySalaryRoleConfig : IEntityTypeConfiguration<StaffPaySalaryRole>
{
    public void Configure(EntityTypeBuilder<StaffPaySalaryRole> entity)
    {
        entity.ToTable("StaffPaySalaryRole");
        entity.HasKey(x => x.Id);
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => new { x.TenantId, x.RoleId }).IsUnique().HasDatabaseName("UX_StaffPaySalaryRole_Tenant_Role");
    }
}

public class StaffPayRuleConfig : IEntityTypeConfiguration<StaffPayRule>
{
    public void Configure(EntityTypeBuilder<StaffPayRule> entity)
    {
        entity.ToTable("StaffPayRule");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Work).HasConversion<byte>().HasColumnType("tinyint");
        entity.Property(x => x.Method).HasConversion<byte>().HasColumnType("tinyint");
        entity.Property(x => x.Unit).HasConversion<byte>().HasColumnType("tinyint");
        entity.Property(x => x.PercentBase).HasConversion<byte>().HasColumnType("tinyint");
        entity.Property(x => x.EarnWhen).HasConversion<byte>().HasColumnType("tinyint");
        entity.Property(x => x.EffectiveFrom).HasColumnType("char(10)").IsRequired();
        entity.Property(x => x.Rate).HasPrecision(18, 3);
        entity.Property(x => x.TiersJson).HasMaxLength(1000);
        entity.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.RemovedAtUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        // SQL Server treats nulls as equal here, so a role has one rule per day too.
        entity.HasIndex(x => new { x.TenantId, x.RoleId, x.Work, x.UserId, x.ProjectTypeId, x.EffectiveFrom })
            .IsUnique().HasFilter("[RemovedAtUtc] IS NULL").HasDatabaseName("UX_StaffPayRule_Key");
    }
}

public class StaffPaySalaryConfig : IEntityTypeConfiguration<StaffPaySalary>
{
    public void Configure(EntityTypeBuilder<StaffPaySalary> entity)
    {
        entity.ToTable("StaffPaySalary");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.FromMonth).HasColumnType("char(7)").IsRequired();
        entity.Property(x => x.Amount).HasPrecision(18, 2);
        entity.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.RemovedAtUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => new { x.TenantId, x.RoleId, x.UserId, x.FromMonth })
            .IsUnique().HasFilter("[RemovedAtUtc] IS NULL").HasDatabaseName("UX_StaffPaySalary_Key");
    }
}

public class StaffPayManualAmountConfig : IEntityTypeConfiguration<StaffPayManualAmount>
{
    public void Configure(EntityTypeBuilder<StaffPayManualAmount> entity)
    {
        entity.ToTable("StaffPayManualAmount");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Work).HasConversion<byte>().HasColumnType("tinyint");
        entity.Property(x => x.Amount).HasPrecision(18, 2);
        entity.Property(x => x.Reason).HasMaxLength(StaffPayManualAmount.ReasonMaxLength);
        entity.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.RemovedAtUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => new { x.TenantId, x.Work, x.SourceId, x.RoleId, x.UserId })
            .IsUnique().HasFilter("[RemovedAtUtc] IS NULL").HasDatabaseName("UX_StaffPayManualAmount_Key");
    }
}

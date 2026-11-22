using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Loyalty;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class LoyaltyAccountConfig : IEntityTypeConfiguration<LoyaltyAccount>
{
    public void Configure(EntityTypeBuilder<LoyaltyAccount> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.CreditBalance).HasColumnType("decimal(18,0)").IsRequired();
        entity.Property(x => x.PointsBalance).IsRequired();

        entity.HasOne(x => x.Family).WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Restrict);

        // One account per family — the database settles the get-or-create race.
        entity.HasIndex(x => new { x.TenantId, x.FamilyId }).IsUnique().HasDatabaseName("UX_LoyaltyAccount_Tenant_Family");

        // Balances can never go negative, whatever the application does.
        entity.ToTable(t =>
        {
            t.HasCheckConstraint("CK_LoyaltyAccount_Credit_NonNegative", "[CreditBalance] >= 0");
            t.HasCheckConstraint("CK_LoyaltyAccount_Points_NonNegative", "[PointsBalance] >= 0");
        });
    }
}

public class LoyaltyLedgerEntryConfig : IEntityTypeConfiguration<LoyaltyLedgerEntry>
{
    public void Configure(EntityTypeBuilder<LoyaltyLedgerEntry> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();

        entity.Property(x => x.Type).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Action).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Value).HasColumnType("decimal(18,0)").IsRequired();
        entity.Property(x => x.Note).HasMaxLength(1000);

        entity.HasOne(x => x.Family).WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(x => new { x.TenantId, x.FamilyId, x.Id }).HasDatabaseName("IX_LoyaltyLedger_Tenant_Family");
        entity.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("IX_LoyaltyLedger_Tenant_Id");
    }
}

public class LoyaltyReferralConfig : IEntityTypeConfiguration<LoyaltyReferral>
{
    public void Configure(EntityTypeBuilder<LoyaltyReferral> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();
        entity.Property(x => x.Status).HasConversion<byte>().HasColumnType("tinyint").IsRequired();

        entity.HasOne(x => x.ReferrerFamily).WithMany().HasForeignKey(x => x.ReferrerFamilyId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.ReferredFamily).WithMany().HasForeignKey(x => x.ReferredFamilyId).OnDelete(DeleteBehavior.Restrict);

        // A family is referred at most once.
        entity.HasIndex(x => new { x.TenantId, x.ReferredFamilyId }).IsUnique().HasDatabaseName("UX_LoyaltyReferral_Tenant_Referred");
        entity.HasIndex(x => new { x.TenantId, x.ReferrerFamilyId }).HasDatabaseName("IX_LoyaltyReferral_Tenant_Referrer");
    }
}

public class LoyaltyCampaignConfig : IEntityTypeConfiguration<LoyaltyCampaign>
{
    public void Configure(EntityTypeBuilder<LoyaltyCampaign> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
        entity.Property(x => x.Event).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Target).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.RewardCredit).HasColumnType("decimal(18,0)").IsRequired();
        entity.Property(x => x.RewardCouponPercent).HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.MinAmount).HasColumnType("decimal(18,0)").IsRequired();
        entity.Property(x => x.Budget).HasColumnType("decimal(18,0)").IsRequired();

        entity.HasIndex(x => new { x.TenantId, x.IsActive }).HasDatabaseName("IX_LoyaltyCampaign_Tenant_Active");
    }
}

public class LoyaltySettingsConfig : IEntityTypeConfiguration<LoyaltySettings>
{
    public void Configure(EntityTypeBuilder<LoyaltySettings> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.MinAmount).HasColumnType("decimal(18,0)").IsRequired();
        entity.Property(x => x.PointRatio).HasColumnType("decimal(18,0)").IsRequired();
        entity.Property(x => x.PointValue).HasColumnType("decimal(18,0)").IsRequired();
        entity.Property(x => x.SmsAward).HasMaxLength(500);
        entity.Property(x => x.SmsExpire).HasMaxLength(500);
        entity.Property(x => x.SmsWelcome).HasMaxLength(500);

        entity.HasIndex(x => x.TenantId).IsUnique().HasDatabaseName("UX_LoyaltySettings_Tenant");
    }
}

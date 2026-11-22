using Studio.Domain.Enums;

namespace Studio.Domain.Entities.Loyalty;

/// <summary>
/// Balance cache of one family's loyalty account, created lazily on first use (a family without a row has zero
/// balances). The <see cref="LoyaltyLedgerEntry"/> rows are the source of truth; a balance only changes in the same
/// transaction that appends the matching ledger entry.
/// </summary>
public class LoyaltyAccount : BaseEntity
{
    public long FamilyId { get; set; }
    public Family Family { get; set; }

    /// <summary>Spendable credit, in the tenant's price unit. Never negative.</summary>
    public decimal CreditBalance { get; set; }
    /// <summary>Loyalty points. Never negative.</summary>
    public int PointsBalance { get; set; }
}

/// <summary>Append-only record of every change to a loyalty account; corrections are compensating entries.</summary>
public class LoyaltyLedgerEntry : BaseTenantEntity
{
    public long FamilyId { get; set; }
    public Family Family { get; set; }

    public LoyaltyLedgerTypes Type { get; set; }
    public LoyaltyLedgerActions Action { get; set; }
    /// <summary>Signed amount: credit (currency), points, or coupon percent. Negative for consumption/expiry.</summary>
    public decimal Value { get; set; }
    public string Note { get; set; }
}

/// <summary>"<see cref="ReferrerFamilyId"/> referred <see cref="ReferredFamilyId"/>", set when the referred family is registered.</summary>
public class LoyaltyReferral : BaseTenantEntity
{
    public long ReferrerFamilyId { get; set; }
    public Family ReferrerFamily { get; set; }
    public long ReferredFamilyId { get; set; }
    public Family ReferredFamily { get; set; }

    public LoyaltyReferralStatuses Status { get; set; } = LoyaltyReferralStatuses.Pending;
}

public class LoyaltyCampaign : BaseEntity
{
    public string Title { get; set; }
    public LoyaltyCampaignEvents Event { get; set; }
    public LoyaltyCampaignTargets Target { get; set; }

    public decimal RewardCredit { get; set; }
    public int RewardPoints { get; set; }
    /// <summary>Discount-coupon percent, 0–100; 0 = no coupon.</summary>
    public byte RewardCouponPercent { get; set; }

    public int ExpiryDays { get; set; }
    public decimal MinAmount { get; set; }
    public decimal Budget { get; set; }

    public bool IsActive { get; set; }
    public int UsedCount { get; set; }
}

/// <summary>Tenant's loyalty rules (one row per tenant, created on first save; defaults apply until then).</summary>
public class LoyaltySettings : BaseEntity
{
    public bool CreditEnabled { get; set; } = true;
    public bool CouponEnabled { get; set; } = true;
    public bool PointsEnabled { get; set; } = true;
    public bool Stacking { get; set; }
    public bool OnlySettled { get; set; } = true;
    public bool SmsEnabled { get; set; } = true;

    public int DefaultExpiryDays { get; set; } = 90;
    public decimal MinAmount { get; set; } = 1_000_000;
    /// <summary>Currency spent per one point.</summary>
    public decimal PointRatio { get; set; } = 100_000;
    /// <summary>Currency value of one point when converted.</summary>
    public decimal PointValue { get; set; } = 10_000;

    public string SmsAward { get; set; }
    public string SmsExpire { get; set; }
    public string SmsWelcome { get; set; }
}

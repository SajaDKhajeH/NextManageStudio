namespace Studio.Domain.Enums;

/// <summary>What a ledger entry changes. Stored as tinyint.</summary>
public enum LoyaltyLedgerTypes : byte
{
    Credit = 1,
    Points = 2,
    Coupon = 3
}

/// <summary>Why a ledger entry exists. Stored as tinyint.</summary>
public enum LoyaltyLedgerActions : byte
{
    Award = 1,
    Issue = 2,
    Redeem = 3,
    Adjust = 4,
    Reverse = 5,
    Expire = 6
}

/// <summary>Lifecycle of a referral. Stored as tinyint.</summary>
public enum LoyaltyReferralStatuses : byte
{
    Pending = 1,
    Eligible = 2,
    Rewarded = 3,
    Rejected = 4,
    Reversed = 5
}

/// <summary>Event that triggers a campaign. Stored as tinyint.</summary>
public enum LoyaltyCampaignEvents : byte
{
    ReferralSettled = 1,
    ThirdProject = 2,
    Returning = 3,
    Birthday = 4,
    Manual = 5
}

/// <summary>Who receives a campaign reward. Stored as tinyint.</summary>
public enum LoyaltyCampaignTargets : byte
{
    Both = 1,
    Referrer = 2,
    Customer = 3
}

using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Entities.Loyalty;
using Studio.Domain.Enums;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Loyalty;

// DTO property names are the JSON keys of the Loyalty*.aspx pages (assets/js/loyalty/loyalty-app.js).

public class LoyaltyDashboardDto
{
    public int MemberCount { get; set; }
    public int SuccessfulReferrals { get; set; }
    public decimal TotalCredit { get; set; }
    public int AwardsIssued { get; set; }
    public List<LoyaltyCampaignUsageDto> Campaigns { get; set; } = new();
    public List<LoyaltyLedgerItemDto> RecentActivity { get; set; } = new();
}

public class LoyaltyCampaignUsageDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public int Used { get; set; }
}

public class LoyaltyMemberDto
{
    /// <summary>The family id.</summary>
    public long Id { get; set; }
    public string Title { get; set; }
    /// <summary>Masked — the full number never leaves the API.</summary>
    public string Mobile { get; set; }
    public string Code { get; set; }
    public decimal Credit { get; set; }
    public int Points { get; set; }
    public int CouponCount { get; set; }
    /// <summary>Successful (rewarded) referrals made by this family.</summary>
    public int Referrals { get; set; }
    public bool Active { get; set; }
}

public class LoyaltyMemberDetailDto : LoyaltyMemberDto
{
    public List<string> Coupons { get; set; } = new();
    public long? ReferrerId { get; set; }
    public string ReferrerTitle { get; set; }
    public List<LoyaltyLedgerItemDto> Transactions { get; set; } = new();
}

public class LoyaltyLedgerItemDto
{
    public long Id { get; set; }
    public long FamilyId { get; set; }
    public string FamilyTitle { get; set; }
    /// <summary>credit | points | coupon</summary>
    public string Type { get; set; }
    /// <summary>award | issue | redeem | adjust | reverse | expire</summary>
    public string Action { get; set; }
    public decimal Value { get; set; }
    public string Note { get; set; }
    /// <summary>Shamsi <c>yyyy/MM/dd</c>.</summary>
    public string Date { get; set; }
}

public class LoyaltyReferralDto
{
    public long Id { get; set; }
    public long ReferrerId { get; set; }
    public string ReferrerTitle { get; set; }
    public long ReferredId { get; set; }
    public string ReferredTitle { get; set; }
    /// <summary>pending | eligible | rewarded | rejected | reversed</summary>
    public string Status { get; set; }
    public string Date { get; set; }
}

public class LoyaltyCampaignDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    /// <summary>referral_settled | third_project | returning | birthday | manual</summary>
    public string Event { get; set; }
    /// <summary>both | referrer | customer</summary>
    public string Target { get; set; }
    public bool Active { get; set; }
    public decimal RewardCredit { get; set; }
    public int RewardPoints { get; set; }
    public int RewardCoupon { get; set; }
    public int Expiry { get; set; }
    public decimal MinAmount { get; set; }
    public decimal Budget { get; set; }
    public int Used { get; set; }
}

public class LoyaltySettingsDto
{
    public bool Credit { get; set; } = true;
    public bool Coupon { get; set; } = true;
    public bool Points { get; set; } = true;
    public bool Stacking { get; set; }
    public bool OnlySettled { get; set; } = true;
    public bool SmsEnabled { get; set; } = true;
    public int DefaultExpiry { get; set; } = 90;
    public decimal MinAmount { get; set; }
    public decimal PointRatio { get; set; } = 100_000;
    public decimal PointValue { get; set; }
    public string SmsAward { get; set; }
    public string SmsExpire { get; set; }
    public string SmsWelcome { get; set; }
}

public class EligibleReferrerDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Mobile { get; set; }
}

public static class LoyaltyRules
{
    public const string DisabledMessage = "باشگاه مشتریان برای این مجموعه فعال نیست";
    public const int MaxPageSize = 100;

    public const string DefaultSmsAward = "{name} عزیز، جایزه جدید باشگاه مشتریان برای شما فعال شد. موجودی: {balance}";
    public const string DefaultSmsExpire = "{name} عزیز، اعتبار باشگاه شما در تاریخ {date} منقضی می‌شود.";
    public const string DefaultSmsWelcome = "به باشگاه مشتریان خوش آمدید. کد معرفی شما {code} است.";

    public const decimal DefaultMinAmount = 1_000_000;
    public const decimal DefaultPointValue = 10_000;

    /// <summary>
    /// Whether the club works for the tenant: made available by the platform and switched on in Settings.aspx. Off when
    /// either was never saved. <paramref name="tenantId"/> must be the unit of work's current tenant.
    /// </summary>
    public static async Task<bool> IsEnabledAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
        => await TenantFeatureStore.IsEnabledAsync(uow, TenantFeatureKeys.Loyalty, ct) && await uow.Settings
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.LoyaltyClubEnabled)
            .Select(x => x.Value)
            .FirstOrDefaultAsync(ct) == "1";

    /// <summary>Family-derived referral code, unique per tenant by construction (<c>ST-00101</c>).</summary>
    public static string Code(long familyId) => "ST-" + familyId.ToString("D5");

    /// <summary>Keeps the first four and last three characters (<c>0912***001</c>).</summary>
    public static string MaskMobile(string mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile)) return null;
        var m = mobile.Trim();
        return m.Length <= 7 ? new string('*', m.Length) : m[..4] + "***" + m[^3..];
    }

    public static string NormalizeSearch(string s)
        => string.IsNullOrWhiteSpace(s) ? null : s.Trim().Replace('ي', 'ی').Replace('ك', 'ک');

    public static string Wire(LoyaltyLedgerTypes t) => t.ToString().ToLowerInvariant();
    public static string Wire(LoyaltyLedgerActions a) => a.ToString().ToLowerInvariant();
    public static string Wire(LoyaltyReferralStatuses s) => s.ToString().ToLowerInvariant();
    public static string Wire(LoyaltyCampaignTargets t) => t.ToString().ToLowerInvariant();

    private static readonly Dictionary<LoyaltyCampaignEvents, string> EventWire = new()
    {
        [LoyaltyCampaignEvents.ReferralSettled] = "referral_settled",
        [LoyaltyCampaignEvents.ThirdProject] = "third_project",
        [LoyaltyCampaignEvents.Returning] = "returning",
        [LoyaltyCampaignEvents.Birthday] = "birthday",
        [LoyaltyCampaignEvents.Manual] = "manual"
    };

    public static string Wire(LoyaltyCampaignEvents e) => EventWire[e];

    public static bool TryParseEvent(string wire, out LoyaltyCampaignEvents result)
    {
        var hit = EventWire.FirstOrDefault(x => x.Value == wire);
        result = hit.Key;
        return hit.Value != null;
    }

    public static bool TryParseTarget(string wire, out LoyaltyCampaignTargets result)
    {
        result = default;
        foreach (var t in Enum.GetValues<LoyaltyCampaignTargets>())
            if (string.Equals(Wire(t), wire, StringComparison.Ordinal)) { result = t; return true; }
        return false;
    }

    public static bool TryParseLedgerType(string wire, out LoyaltyLedgerTypes result)
    {
        result = default;
        foreach (var t in Enum.GetValues<LoyaltyLedgerTypes>())
            if (string.Equals(Wire(t), wire, StringComparison.Ordinal)) { result = t; return true; }
        return false;
    }

    public static LoyaltyCampaignDto Map(LoyaltyCampaign c) => new()
    {
        Id = c.Id,
        Title = c.Title,
        Event = Wire(c.Event),
        Target = Wire(c.Target),
        Active = c.IsActive,
        RewardCredit = c.RewardCredit,
        RewardPoints = c.RewardPoints,
        RewardCoupon = c.RewardCouponPercent,
        Expiry = c.ExpiryDays,
        MinAmount = c.MinAmount,
        Budget = c.Budget,
        Used = c.UsedCount
    };
}

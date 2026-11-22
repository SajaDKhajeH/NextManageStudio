using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Loyalty;

namespace Studio.Application.Features.Loyalty.Queries.GetLoyaltySettings;

/// <summary>LoyaltySettings.aspx: the tenant's loyalty rules (defaults until first saved).</summary>
public record GetLoyaltySettingsQuery : IRequest<Result<LoyaltySettingsDto>>;

public class GetLoyaltySettingsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetLoyaltySettingsQuery, Result<LoyaltySettingsDto>>
{
    public async Task<Result<LoyaltySettingsDto>> Handle(GetLoyaltySettingsQuery request, CancellationToken ct)
    {
        var row = await uow.LoyaltySettings.AsNoTracking().FirstOrDefaultAsync(ct);
        return Result<LoyaltySettingsDto>.Ok(Map(row));
    }

    internal static LoyaltySettingsDto Map(LoyaltySettings row) => row == null
        ? new LoyaltySettingsDto
        {
            MinAmount = LoyaltyRules.DefaultMinAmount,
            PointValue = LoyaltyRules.DefaultPointValue,
            SmsAward = LoyaltyRules.DefaultSmsAward,
            SmsExpire = LoyaltyRules.DefaultSmsExpire,
            SmsWelcome = LoyaltyRules.DefaultSmsWelcome
        }
        : new LoyaltySettingsDto
        {
            Credit = row.CreditEnabled,
            Coupon = row.CouponEnabled,
            Points = row.PointsEnabled,
            Stacking = row.Stacking,
            OnlySettled = row.OnlySettled,
            SmsEnabled = row.SmsEnabled,
            DefaultExpiry = row.DefaultExpiryDays,
            MinAmount = row.MinAmount,
            PointRatio = row.PointRatio,
            PointValue = row.PointValue,
            SmsAward = row.SmsAward,
            SmsExpire = row.SmsExpire,
            SmsWelcome = row.SmsWelcome
        };
}

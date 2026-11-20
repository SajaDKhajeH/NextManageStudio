using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Loyalty.Queries.GetLoyaltyMember;

/// <summary>LoyaltyMembers.aspx member file (also opened from the family / invoice screens with <c>?familyId=</c>).</summary>
public record GetLoyaltyMemberQuery(long FamilyId) : IRequest<Result<LoyaltyMemberDetailDto>>;

public class GetLoyaltyMemberQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetLoyaltyMemberQuery, Result<LoyaltyMemberDetailDto>>
{
    private const int TransactionLimit = 20;

    public async Task<Result<LoyaltyMemberDetailDto>> Handle(GetLoyaltyMemberQuery request, CancellationToken ct)
    {
        var family = await uow.Families.AsNoTracking()
            .Where(x => x.Id == request.FamilyId)
            .Select(x => new
            {
                x.Id,
                x.Title,
                x.Active,
                FatherMobile = x.Father == null ? null : x.Father.Mobile,
                MotherMobile = x.Mother == null ? null : x.Mother.Mobile
            })
            .FirstOrDefaultAsync(ct);
        if (family == null)
            return Result<LoyaltyMemberDetailDto>.NotFound("خانواده پیدا نشد");

        var account = await uow.LoyaltyAccounts.AsNoTracking()
            .Where(x => x.FamilyId == request.FamilyId)
            .Select(x => new { x.CreditBalance, x.PointsBalance })
            .FirstOrDefaultAsync(ct);

        var referrer = await uow.LoyaltyReferrals.AsNoTracking()
            .Where(x => x.ReferredFamilyId == request.FamilyId)
            .Select(x => new { x.ReferrerFamilyId, x.ReferrerFamily.Title })
            .FirstOrDefaultAsync(ct);

        var referrals = await uow.LoyaltyReferrals.AsNoTracking()
            .CountAsync(x => x.ReferrerFamilyId == request.FamilyId && x.Status == LoyaltyReferralStatuses.Rewarded, ct);

        var recent = await uow.LoyaltyLedgerEntries.AsNoTracking()
            .Where(x => x.FamilyId == request.FamilyId)
            .OrderByDescending(x => x.Id)
            .Take(TransactionLimit)
            .Select(x => new { x.Id, x.Type, x.Action, x.Value, x.Note, x.CreationTime })
            .ToListAsync(ct);

        // A coupon is active while its code (the entry note) has an Issue entry and no later Redeem/Expire/Reverse.
        var couponEntries = await uow.LoyaltyLedgerEntries.AsNoTracking()
            .Where(x => x.FamilyId == request.FamilyId && x.Type == LoyaltyLedgerTypes.Coupon)
            .OrderBy(x => x.Id)
            .Select(x => new { x.Action, x.Note })
            .ToListAsync(ct);
        var activeCoupons = new List<string>();
        foreach (var entry in couponEntries)
        {
            if (entry.Action == LoyaltyLedgerActions.Issue) activeCoupons.Add(entry.Note);
            else activeCoupons.Remove(entry.Note);
        }

        return Result<LoyaltyMemberDetailDto>.Ok(new LoyaltyMemberDetailDto
        {
            Id = family.Id,
            Title = family.Title,
            Active = family.Active,
            Mobile = LoyaltyRules.MaskMobile(!string.IsNullOrWhiteSpace(family.MotherMobile) ? family.MotherMobile : family.FatherMobile),
            Code = LoyaltyRules.Code(family.Id),
            Credit = account?.CreditBalance ?? 0,
            Points = account?.PointsBalance ?? 0,
            CouponCount = activeCoupons.Count,
            Coupons = activeCoupons,
            Referrals = referrals,
            ReferrerId = referrer?.ReferrerFamilyId,
            ReferrerTitle = referrer?.Title,
            Transactions = recent.Select(x => new LoyaltyLedgerItemDto
            {
                Id = x.Id,
                FamilyId = family.Id,
                FamilyTitle = family.Title,
                Type = LoyaltyRules.Wire(x.Type),
                Action = LoyaltyRules.Wire(x.Action),
                Value = x.Value,
                Note = x.Note,
                Date = x.CreationTime.ToShamsi()
            }).ToList()
        });
    }
}

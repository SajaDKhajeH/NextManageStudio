using Studio.Domain.Enums;
using Studio.Shared.Dtos;

namespace Studio.Application.Features.Loyalty.Queries.GetLoyaltyMembers;

/// <summary>
/// LoyaltyMembers.aspx list. Every family is a member (its loyalty account is created lazily, zero balances until
/// then). <see cref="PageIndex"/> is 1-based.
/// </summary>
public class GetLoyaltyMembersQuery : IRequest<Result<PaginatedResultDto<LoyaltyMemberDto>>>
{
    /// <summary>Family title, referral code (<c>ST-00101</c>) or part of a parent's mobile.</summary>
    public string Search { get; set; }
    /// <summary>all | active | inactive</summary>
    public string Status { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetLoyaltyMembersQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetLoyaltyMembersQuery, Result<PaginatedResultDto<LoyaltyMemberDto>>>
{
    public async Task<Result<PaginatedResultDto<LoyaltyMemberDto>>> Handle(GetLoyaltyMembersQuery request, CancellationToken ct)
    {
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, LoyaltyRules.MaxPageSize);

        var families = uow.Families.AsNoTracking();

        if (request.Status == "active") families = families.Where(x => x.Active);
        else if (request.Status == "inactive") families = families.Where(x => !x.Active);

        var search = LoyaltyRules.NormalizeSearch(request.Search);
        if (search != null)
        {
            var codeId = TryParseCode(search);
            families = families.Where(x =>
                x.Title.Contains(search) ||
                (codeId != null && x.Id == codeId) ||
                (x.Father != null && x.Father.Mobile.Contains(search)) ||
                (x.Mother != null && x.Mother.Mobile.Contains(search)));
        }

        var total = await families.CountAsync(ct);

        var accounts = uow.LoyaltyAccounts.AsNoTracking();
        var ledger = uow.LoyaltyLedgerEntries.AsNoTracking();
        var referrals = uow.LoyaltyReferrals.AsNoTracking();

        var rows = await families
            .OrderBy(x => x.Title).ThenBy(x => x.Id)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new
            {
                f.Id,
                f.Title,
                f.Active,
                FatherMobile = f.Father == null ? null : f.Father.Mobile,
                MotherMobile = f.Mother == null ? null : f.Mother.Mobile,
                Credit = accounts.Where(a => a.FamilyId == f.Id).Select(a => (decimal?)a.CreditBalance).FirstOrDefault() ?? 0,
                Points = accounts.Where(a => a.FamilyId == f.Id).Select(a => (int?)a.PointsBalance).FirstOrDefault() ?? 0,
                CouponsIssued = ledger.Count(l => l.FamilyId == f.Id && l.Type == LoyaltyLedgerTypes.Coupon && l.Action == LoyaltyLedgerActions.Issue),
                CouponsClosed = ledger.Count(l => l.FamilyId == f.Id && l.Type == LoyaltyLedgerTypes.Coupon && l.Action != LoyaltyLedgerActions.Issue),
                Referrals = referrals.Count(r => r.ReferrerFamilyId == f.Id && r.Status == LoyaltyReferralStatuses.Rewarded)
            })
            .ToListAsync(ct);

        var items = rows.Select(x => new LoyaltyMemberDto
        {
            Id = x.Id,
            Title = x.Title,
            Active = x.Active,
            Mobile = LoyaltyRules.MaskMobile(!string.IsNullOrWhiteSpace(x.MotherMobile) ? x.MotherMobile : x.FatherMobile),
            Code = LoyaltyRules.Code(x.Id),
            Credit = x.Credit,
            Points = x.Points,
            CouponCount = Math.Max(0, x.CouponsIssued - x.CouponsClosed),
            Referrals = x.Referrals
        }).ToList();

        return Result<PaginatedResultDto<LoyaltyMemberDto>>.Ok(new PaginatedResultDto<LoyaltyMemberDto>
        {
            Items = items,
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = total
        });
    }

    /// <summary><c>ST-00101</c> (or just <c>00101</c>) → 101; null when the text is not a code.</summary>
    internal static long? TryParseCode(string text)
    {
        var digits = text.StartsWith("ST-", StringComparison.OrdinalIgnoreCase) ? text[3..] : text;
        return digits.Length > 0 && digits.Length <= 18 && digits.All(char.IsAsciiDigit) && long.TryParse(digits, out var id) ? id : null;
    }
}

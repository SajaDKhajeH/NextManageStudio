using Studio.Domain.Enums;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Loyalty.Queries.GetLoyaltyReferrals;

/// <summary>LoyaltyTransactions.aspx referral report, newest first. <see cref="PageIndex"/> is 1-based.</summary>
public class GetLoyaltyReferralsQuery : IRequest<Result<PaginatedResultDto<LoyaltyReferralDto>>>
{
    /// <summary>pending | eligible | rewarded | rejected | reversed; empty = all.</summary>
    public string Status { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetLoyaltyReferralsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetLoyaltyReferralsQuery, Result<PaginatedResultDto<LoyaltyReferralDto>>>
{
    public async Task<Result<PaginatedResultDto<LoyaltyReferralDto>>> Handle(GetLoyaltyReferralsQuery request, CancellationToken ct)
    {
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, LoyaltyRules.MaxPageSize);

        var query = uow.LoyaltyReferrals.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var status = Enum.GetValues<LoyaltyReferralStatuses>()
                .Cast<LoyaltyReferralStatuses?>()
                .FirstOrDefault(s => LoyaltyRules.Wire(s.Value) == request.Status);
            if (status == null)
                return Result<PaginatedResultDto<LoyaltyReferralDto>>.Invalid("وضعیت معرفی معتبر نیست");
            query = query.Where(x => x.Status == status);
        }

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderByDescending(x => x.Id)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                x.ReferrerFamilyId,
                ReferrerTitle = x.ReferrerFamily.Title,
                x.ReferredFamilyId,
                ReferredTitle = x.ReferredFamily.Title,
                x.Status,
                x.CreationTime
            })
            .ToListAsync(ct);

        return Result<PaginatedResultDto<LoyaltyReferralDto>>.Ok(new PaginatedResultDto<LoyaltyReferralDto>
        {
            Items = rows.Select(x => new LoyaltyReferralDto
            {
                Id = x.Id,
                ReferrerId = x.ReferrerFamilyId,
                ReferrerTitle = x.ReferrerTitle,
                ReferredId = x.ReferredFamilyId,
                ReferredTitle = x.ReferredTitle,
                Status = LoyaltyRules.Wire(x.Status),
                Date = x.CreationTime.ToShamsi()
            }).ToList(),
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = total
        });
    }
}

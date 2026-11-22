namespace Studio.Application.Features.Loyalty.Queries.GetEligibleReferrers;

/// <summary>Family form: search the families that can be picked as the new customer's referrer.</summary>
public record GetEligibleReferrersQuery(string Q) : IRequest<Result<List<EligibleReferrerDto>>>;

public class GetEligibleReferrersQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetEligibleReferrersQuery, Result<List<EligibleReferrerDto>>>
{
    public const int MinQueryLength = 2;
    private const int Limit = 10;

    public async Task<Result<List<EligibleReferrerDto>>> Handle(GetEligibleReferrersQuery request, CancellationToken ct)
    {
        var q = LoyaltyRules.NormalizeSearch(request.Q);
        if (q == null || q.Length < MinQueryLength)
            return Result<List<EligibleReferrerDto>>.Ok(new List<EligibleReferrerDto>());

        var rows = await uow.Families.AsNoTracking()
            .Where(x => x.Active && (x.Title.Contains(q)
                || (x.Father != null && x.Father.Mobile.Contains(q))
                || (x.Mother != null && x.Mother.Mobile.Contains(q))))
            .OrderBy(x => x.Title).ThenBy(x => x.Id)
            .Take(Limit)
            .Select(x => new
            {
                x.Id,
                x.Title,
                FatherMobile = x.Father == null ? null : x.Father.Mobile,
                MotherMobile = x.Mother == null ? null : x.Mother.Mobile
            })
            .ToListAsync(ct);

        return Result<List<EligibleReferrerDto>>.Ok(rows.Select(x => new EligibleReferrerDto
        {
            Id = x.Id,
            Title = x.Title,
            Mobile = LoyaltyRules.MaskMobile(!string.IsNullOrWhiteSpace(x.MotherMobile) ? x.MotherMobile : x.FatherMobile)
        }).ToList());
    }
}

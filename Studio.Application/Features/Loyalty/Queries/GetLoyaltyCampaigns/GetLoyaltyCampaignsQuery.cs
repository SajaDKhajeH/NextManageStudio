namespace Studio.Application.Features.Loyalty.Queries.GetLoyaltyCampaigns;

/// <summary>LoyaltyCampaigns.aspx: every campaign of the tenant, newest first.</summary>
public record GetLoyaltyCampaignsQuery : IRequest<Result<List<LoyaltyCampaignDto>>>;

public class GetLoyaltyCampaignsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetLoyaltyCampaignsQuery, Result<List<LoyaltyCampaignDto>>>
{
    public async Task<Result<List<LoyaltyCampaignDto>>> Handle(GetLoyaltyCampaignsQuery request, CancellationToken ct)
    {
        var campaigns = await uow.LoyaltyCampaigns.AsNoTracking()
            .OrderByDescending(x => x.Id)
            .ToListAsync(ct);
        return Result<List<LoyaltyCampaignDto>>.Ok(campaigns.Select(LoyaltyRules.Map).ToList());
    }
}

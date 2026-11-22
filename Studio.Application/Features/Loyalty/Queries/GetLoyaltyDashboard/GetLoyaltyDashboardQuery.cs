using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Loyalty.Queries.GetLoyaltyDashboard;

/// <summary>LoyaltyDashboard.aspx: club totals, campaign usage and the latest activity.</summary>
public record GetLoyaltyDashboardQuery : IRequest<Result<LoyaltyDashboardDto>>;

public class GetLoyaltyDashboardQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetLoyaltyDashboardQuery, Result<LoyaltyDashboardDto>>
{
    private const int CampaignLimit = 10;
    private const int ActivityLimit = 5;

    public async Task<Result<LoyaltyDashboardDto>> Handle(GetLoyaltyDashboardQuery request, CancellationToken ct)
    {
        // Sequential on purpose: one DbContext cannot run concurrent queries.
        var memberCount = await uow.Families.AsNoTracking().CountAsync(ct);
        var successfulReferrals = await uow.LoyaltyReferrals.AsNoTracking()
            .CountAsync(x => x.Status == LoyaltyReferralStatuses.Rewarded, ct);
        var totalCredit = await uow.LoyaltyAccounts.AsNoTracking().SumAsync(x => (decimal?)x.CreditBalance, ct) ?? 0;
        var awardsIssued = await uow.LoyaltyLedgerEntries.AsNoTracking()
            .CountAsync(x => x.Action == LoyaltyLedgerActions.Award || x.Action == LoyaltyLedgerActions.Issue, ct);

        var campaigns = await uow.LoyaltyCampaigns.AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Take(CampaignLimit)
            .Select(x => new LoyaltyCampaignUsageDto { Id = x.Id, Title = x.Title, Used = x.UsedCount })
            .ToListAsync(ct);

        var recent = await uow.LoyaltyLedgerEntries.AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Take(ActivityLimit)
            .Select(x => new { x.Id, x.FamilyId, FamilyTitle = x.Family.Title, x.Type, x.Action, x.Value, x.Note, x.CreationTime })
            .ToListAsync(ct);

        return Result<LoyaltyDashboardDto>.Ok(new LoyaltyDashboardDto
        {
            MemberCount = memberCount,
            SuccessfulReferrals = successfulReferrals,
            TotalCredit = totalCredit,
            AwardsIssued = awardsIssued,
            Campaigns = campaigns,
            RecentActivity = recent.Select(x => new LoyaltyLedgerItemDto
            {
                Id = x.Id,
                FamilyId = x.FamilyId,
                FamilyTitle = x.FamilyTitle,
                Type = LoyaltyRules.Wire(x.Type),
                Action = LoyaltyRules.Wire(x.Action),
                Value = x.Value,
                Note = x.Note,
                Date = x.CreationTime.ToShamsi()
            }).ToList()
        });
    }
}

using Studio.Api.Filter;
using Studio.Shared.Constants;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Loyalty;
using Studio.Application.Features.Loyalty.Commands.AdjustLoyaltyBalance;
using Studio.Application.Features.Loyalty.Commands.CreateLoyaltyCampaign;
using Studio.Application.Features.Loyalty.Commands.SaveLoyaltySettings;
using Studio.Application.Features.Loyalty.Commands.SetLoyaltyCampaignActive;
using Studio.Application.Features.Loyalty.Queries.GetEligibleReferrers;
using Studio.Application.Features.Loyalty.Queries.GetLoyaltyCampaigns;
using Studio.Application.Features.Loyalty.Queries.GetLoyaltyDashboard;
using Studio.Application.Features.Loyalty.Queries.GetLoyaltyMember;
using Studio.Application.Features.Loyalty.Queries.GetLoyaltyMembers;
using Studio.Application.Features.Loyalty.Queries.GetLoyaltyReferrals;
using Studio.Application.Features.Loyalty.Queries.GetLoyaltySettings;
using Studio.Application.Features.Loyalty.Queries.GetLoyaltyTransactions;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

/// <summary>
/// Customer loyalty club (Loyalty*.aspx). Reads: Admin and Secretary. Anything that creates or changes club rules
/// or balances: Admin only. Writes also require the club to be switched on for the tenant (Settings.aspx).
/// </summary>
[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
[RequireTenantFeature(TenantFeatureKeys.Loyalty)]
public class LoyaltyController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<LoyaltyDashboardDto>>> Dashboard(CancellationToken ct)
        => await Mediator.Send(new GetLoyaltyDashboardQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<PaginatedResultDto<LoyaltyMemberDto>>>> Members([FromQuery] GetLoyaltyMembersQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<LoyaltyMemberDetailDto>>> Member([FromQuery] long familyId, CancellationToken ct)
        => await Mediator.Send(new GetLoyaltyMemberQuery(familyId), ct);

    [HttpGet]
    public async Task<ActionResult<Result<PaginatedResultDto<LoyaltyLedgerItemDto>>>> Transactions([FromQuery] GetLoyaltyTransactionsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<PaginatedResultDto<LoyaltyReferralDto>>>> Referrals([FromQuery] GetLoyaltyReferralsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>Family form referrer search (min. 2 characters).</summary>
    [HttpGet]
    public async Task<ActionResult<Result<List<EligibleReferrerDto>>>> EligibleReferrers([FromQuery] string q, CancellationToken ct)
        => await Mediator.Send(new GetEligibleReferrersQuery(q), ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<LoyaltyCampaignDto>>>> Campaigns(CancellationToken ct)
        => await Mediator.Send(new GetLoyaltyCampaignsQuery(), ct);

    [HttpPost]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result<LoyaltyCampaignDto>>> CreateCampaign([FromBody] CreateLoyaltyCampaignCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Sets (not toggles) a campaign's active state.</summary>
    [HttpPut]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result<LoyaltyCampaignDto>>> SetCampaignActive([FromBody] SetLoyaltyCampaignActiveCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result>> AdjustBalance([FromBody] AdjustLoyaltyBalanceCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<Result<LoyaltySettingsDto>>> Settings(CancellationToken ct)
        => await Mediator.Send(new GetLoyaltySettingsQuery(), ct);

    [HttpPut]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result<LoyaltySettingsDto>>> Settings([FromBody] SaveLoyaltySettingsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}

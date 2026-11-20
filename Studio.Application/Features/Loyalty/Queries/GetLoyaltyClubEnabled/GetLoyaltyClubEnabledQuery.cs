using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Loyalty.Queries.GetLoyaltyClubEnabled;

/// <summary>
/// Whether the loyalty club is switched on for the tenant. Readable by every staff role (the menu and the family form
/// depend on it); the switch itself is saved by an admin through <c>/Setting/StudioSettings</c>.
/// </summary>
public record GetLoyaltyClubEnabledQuery : IRequest<bool>;

public class GetLoyaltyClubEnabledQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<GetLoyaltyClubEnabledQuery, bool>
{
    public Task<bool> Handle(GetLoyaltyClubEnabledQuery request, CancellationToken ct)
        => LoyaltyRules.IsEnabledAsync(uow, tenantService.CurrentTenant.TenantId, ct);
}

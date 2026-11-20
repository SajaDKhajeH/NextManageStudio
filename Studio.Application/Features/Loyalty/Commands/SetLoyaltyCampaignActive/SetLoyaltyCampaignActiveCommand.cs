using FluentValidation;
using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Loyalty.Commands.SetLoyaltyCampaignActive;

/// <summary>Switches a campaign on or off. Idempotent: the caller states the wanted state, it does not toggle.</summary>
public record SetLoyaltyCampaignActiveCommand(long Id, bool Active) : IRequest<Result<LoyaltyCampaignDto>>;

public class SetLoyaltyCampaignActiveCommandValidator : AbstractValidator<SetLoyaltyCampaignActiveCommand>
{
    public SetLoyaltyCampaignActiveCommandValidator() => RuleFor(x => x.Id).GreaterThan(0);
}

public class SetLoyaltyCampaignActiveCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<SetLoyaltyCampaignActiveCommand, Result<LoyaltyCampaignDto>>
{
    public async Task<Result<LoyaltyCampaignDto>> Handle(SetLoyaltyCampaignActiveCommand request, CancellationToken ct)
    {
        if (!await LoyaltyRules.IsEnabledAsync(uow, tenantService.CurrentTenant.TenantId, ct))
            return Result<LoyaltyCampaignDto>.Forbidden(LoyaltyRules.DisabledMessage);

        var campaign = await uow.LoyaltyCampaigns.FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (campaign == null)
            return Result<LoyaltyCampaignDto>.NotFound("کمپین پیدا نشد");

        if (campaign.IsActive != request.Active)
        {
            campaign.IsActive = request.Active;
            var saved = await uow.SaveChangesAsync(ct);
            if (!saved.Success)
                return saved.Failed<LoyaltyCampaignDto>();
        }

        var result = Result<LoyaltyCampaignDto>.Ok(LoyaltyRules.Map(campaign));
        result.Message = request.Active ? "کمپین فعال شد" : "کمپین غیرفعال شد";
        return result;
    }
}

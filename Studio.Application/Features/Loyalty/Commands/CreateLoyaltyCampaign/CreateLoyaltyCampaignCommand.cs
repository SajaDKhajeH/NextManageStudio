using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Loyalty;

namespace Studio.Application.Features.Loyalty.Commands.CreateLoyaltyCampaign;

/// <summary>LoyaltyCampaigns.aspx wizard save. New campaigns start inactive until an admin switches them on.</summary>
public class CreateLoyaltyCampaignCommand : IRequest<Result<LoyaltyCampaignDto>>
{
    public string Title { get; set; }
    /// <summary>referral_settled | third_project | returning | birthday | manual</summary>
    public string Event { get; set; }
    /// <summary>both | referrer | customer</summary>
    public string Target { get; set; }
    public decimal RewardCredit { get; set; }
    public int RewardPoints { get; set; }
    public int RewardCoupon { get; set; }
    public int Expiry { get; set; }
    public decimal MinAmount { get; set; }
    public decimal Budget { get; set; }
}

public class CreateLoyaltyCampaignCommandValidator : AbstractValidator<CreateLoyaltyCampaignCommand>
{
    public const decimal MaxAmount = 1_000_000_000_000m;

    public CreateLoyaltyCampaignCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("عنوان کمپین را وارد کنید").MaximumLength(200);
        RuleFor(x => x.Event).Must(e => e != null && LoyaltyRules.TryParseEvent(e, out _)).WithMessage("رویداد کمپین معتبر نیست");
        RuleFor(x => x.Target).Must(t => t != null && LoyaltyRules.TryParseTarget(t, out _)).WithMessage("گیرنده پاداش معتبر نیست");
        RuleFor(x => x.RewardCredit).InclusiveBetween(0, MaxAmount).WithMessage("مبلغ اعتبار معتبر نیست");
        RuleFor(x => x.RewardPoints).InclusiveBetween(0, 1_000_000).WithMessage("تعداد امتیاز معتبر نیست");
        RuleFor(x => x.RewardCoupon).InclusiveBetween(0, 100).WithMessage("درصد کوپن باید بین ۰ تا ۱۰۰ باشد");
        RuleFor(x => x)
            .Must(x => x.RewardCredit > 0 || x.RewardPoints > 0 || x.RewardCoupon > 0)
            .WithMessage("حداقل یک جایزه معتبر مشخص کنید");
        RuleFor(x => x.Expiry).InclusiveBetween(1, 3650).WithMessage("مدت اعتبار باید بین ۱ تا ۳۶۵۰ روز باشد");
        RuleFor(x => x.MinAmount).InclusiveBetween(0, MaxAmount).WithMessage("حداقل مبلغ معتبر نیست");
        RuleFor(x => x.Budget).InclusiveBetween(0, MaxAmount).WithMessage("سقف بودجه معتبر نیست");
    }
}

public class CreateLoyaltyCampaignCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<CreateLoyaltyCampaignCommand, Result<LoyaltyCampaignDto>>
{
    public async Task<Result<LoyaltyCampaignDto>> Handle(CreateLoyaltyCampaignCommand request, CancellationToken ct)
    {
        if (!await LoyaltyRules.IsEnabledAsync(uow, tenantService.CurrentTenant.TenantId, ct))
            return Result<LoyaltyCampaignDto>.Forbidden(LoyaltyRules.DisabledMessage);

        LoyaltyRules.TryParseEvent(request.Event, out var campaignEvent);
        LoyaltyRules.TryParseTarget(request.Target, out var target);

        var campaign = new LoyaltyCampaign
        {
            Title = request.Title.Trim(),
            Event = campaignEvent,
            Target = target,
            RewardCredit = request.RewardCredit,
            RewardPoints = request.RewardPoints,
            RewardCouponPercent = (byte)request.RewardCoupon,
            ExpiryDays = request.Expiry,
            MinAmount = request.MinAmount,
            Budget = request.Budget,
            IsActive = false
        };
        uow.LoyaltyCampaigns.Add(campaign);

        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return saved.Failed<LoyaltyCampaignDto>();

        var result = Result<LoyaltyCampaignDto>.Ok(LoyaltyRules.Map(campaign));
        result.Message = "کمپین ثبت شد";
        return result;
    }
}

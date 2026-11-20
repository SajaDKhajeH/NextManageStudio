using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Loyalty;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Loyalty.Commands.AdjustLoyaltyBalance;

/// <summary>
/// Manual balance correction (LoyaltyTransactions.aspx). Recorded as an <see cref="LoyaltyLedgerActions.Adjust"/> ledger
/// entry — a ledger row is never edited or deleted, so a mistake is fixed by another adjustment.
/// </summary>
public class AdjustLoyaltyBalanceCommand : IRequest<Result>
{
    public long FamilyId { get; set; }
    /// <summary>credit | points</summary>
    public string Type { get; set; }
    /// <summary>Signed, non-zero. Credit in the tenant's price unit.</summary>
    public decimal Value { get; set; }
    public string Reason { get; set; }
}

public class AdjustLoyaltyBalanceCommandValidator : AbstractValidator<AdjustLoyaltyBalanceCommand>
{
    public const int MinReasonLength = 8;
    public const int MaxReasonLength = 500;

    public AdjustLoyaltyBalanceCommandValidator()
    {
        RuleFor(x => x.FamilyId).GreaterThan(0).WithMessage("خانواده را انتخاب کنید");
        RuleFor(x => x.Type).Must(t => t is "credit" or "points").WithMessage("نوع اصلاح معتبر نیست");
        RuleFor(x => x.Value).NotEqual(0).WithMessage("مقدار اصلاح نمی‌تواند صفر باشد")
            .InclusiveBetween(-1_000_000_000_000m, 1_000_000_000_000m).WithMessage("مقدار اصلاح معتبر نیست");
        RuleFor(x => x.Value)
            .Must(v => v == decimal.Truncate(v)).WithMessage("مقدار باید عدد صحیح باشد")
            .Must(v => Math.Abs(v) <= int.MaxValue).When(x => x.Type == "points").WithMessage("تعداد امتیاز معتبر نیست");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("دلیل اصلاح الزامی است")
            .MinimumLength(MinReasonLength).WithMessage("دلیل اصلاح باید حداقل ۸ حرف باشد")
            .MaximumLength(MaxReasonLength);
    }
}

public class AdjustLoyaltyBalanceCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<AdjustLoyaltyBalanceCommand, Result>
{
    public const string NegativeBalanceMessage = "موجودی نمی‌تواند منفی شود";

    public async Task<Result> Handle(AdjustLoyaltyBalanceCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        if (!await LoyaltyRules.IsEnabledAsync(uow, tenantId, ct))
            return Result.Forbidden(LoyaltyRules.DisabledMessage);

        if (!await uow.Families.AnyAsync(x => x.Id == request.FamilyId, ct))
            return Result.NotFound("خانواده پیدا نشد");

        var isCredit = request.Type == "credit";

        // Read-modify-write of a balance under one lock, in one transaction with its ledger entry.
        return await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"loyalty-account:{tenantId}:{request.FamilyId}", tct);

            var account = await uow.LoyaltyAccounts.FirstOrDefaultAsync(x => x.FamilyId == request.FamilyId, tct);
            if (account == null)
            {
                account = new LoyaltyAccount { FamilyId = request.FamilyId };
                uow.LoyaltyAccounts.Add(account);
            }

            if (isCredit)
            {
                if (account.CreditBalance + request.Value < 0)
                    return Result.Invalid(NegativeBalanceMessage);
                account.CreditBalance += request.Value;
            }
            else
            {
                var points = (int)request.Value;
                if ((long)account.PointsBalance + points < 0)
                    return Result.Invalid(NegativeBalanceMessage);
                account.PointsBalance += points;
            }

            uow.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry
            {
                FamilyId = request.FamilyId,
                Type = isCredit ? LoyaltyLedgerTypes.Credit : LoyaltyLedgerTypes.Points,
                Action = LoyaltyLedgerActions.Adjust,
                Value = request.Value,
                Note = "اصلاح مدیریتی: " + request.Reason.Trim()
            });

            var saved = await uow.SaveChangesAsync(tct);
            return saved.Success ? Result.Ok("اصلاح موجودی ثبت شد") : saved;
        }, ct);
    }
}

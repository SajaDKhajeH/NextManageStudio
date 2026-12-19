using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Site.BankAccounts;

/// <summary>Creates or changes the card and IBAN of a fund/bank item. Admin only (the API enforces it); every real change is recorded.</summary>
public record SaveBankAccountCommand(long ItemId, string OwnerName, string CardNumber, string Sheba, bool ShownOnSite) : IRequest<Result>;

public class SaveBankAccountCommandValidator : AbstractValidator<SaveBankAccountCommand>
{
    public SaveBankAccountCommandValidator()
    {
        RuleFor(x => x.ItemId).GreaterThan(0);
        RuleFor(x => x.OwnerName).MaximumLength(BankAccountProfile.OwnerMaxLength);
        RuleFor(x => x.CardNumber).MaximumLength(40);
        RuleFor(x => x.Sheba).MaximumLength(40);
    }
}

public class SaveBankAccountCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser)
    : IRequestHandler<SaveBankAccountCommand, Result>
{
    public async Task<Result> Handle(SaveBankAccountCommand request, CancellationToken cancellationToken)
    {
        var owner = request.OwnerName?.Trim();
        var card = BankAccountRules.NormalizeCard(request.CardNumber);
        var sheba = BankAccountRules.NormalizeSheba(request.Sheba);

        var check = BankAccountRules.Check(owner, card, sheba);
        if (!check.Success)
            return check;

        return await uow.ExecuteInTransactionAsync(async ct =>
        {
            // Two admins saving the same account at once must not both "create" it, nor lose each other's history row.
            await uow.AcquireExclusiveLockAsync($"site-bank-{request.ItemId}", ct);
            await uow.AcquireExclusiveLockAsync("site-payment", ct);

            var isBank = await uow.Items.AnyAsync(x => x.Id == request.ItemId && x.CategoryId == (short)Categories.FundAndBank, ct);
            if (!isBank)
                return Result.NotFound(BankAccountRules.NotABankItem);

            var profile = await uow.BankAccountProfiles.FirstOrDefaultAsync(x => x.ItemId == request.ItemId, ct);
            if (profile is not null
                && profile.OwnerName == owner && profile.CardNumber == card && profile.Sheba == sheba && profile.ShownOnSite == request.ShownOnSite)
                return Result.Ok();

            // A studio that takes receipts must keep an account to pay to: this save may not take the last one away.
            var mode = await uow.SiteProfiles.Select(x => (SitePaymentMode?)x.PaymentMode).FirstOrDefaultAsync(ct) ?? SitePaymentMode.NoPayment;
            if (SitePaymentRules.UsesReceipt(mode))
            {
                var others = await uow.BankAccountProfiles.CountAsync(x => x.ItemId != request.ItemId && x.ShownOnSite && (x.CardNumber != null || x.Sheba != null), ct);
                var mine = request.ShownOnSite ? 1 : 0;
                var refused = SitePaymentRules.Check(SitePaymentMode.Receipt, true, others + mine);
                if (!refused.Success)
                    return refused;
            }

            var now = DateTime.UtcNow;
            uow.BankAccountChanges.Add(new BankAccountChange
            {
                ItemId = request.ItemId,
                ChangedAtUtc = now,
                ChangedByUserId = currentUser.UserId,
                ImpersonatedBy = currentUser.ImpersonatorUserName,
                OldOwnerName = profile?.OwnerName,
                OldCardNumber = profile?.CardNumber,
                OldSheba = profile?.Sheba,
                OldShownOnSite = profile?.ShownOnSite,
                NewOwnerName = owner,
                NewCardNumber = card,
                NewSheba = sheba,
                NewShownOnSite = request.ShownOnSite
            });

            if (profile is null)
            {
                profile = new BankAccountProfile { ItemId = request.ItemId };
                uow.BankAccountProfiles.Add(profile);
            }
            profile.OwnerName = owner;
            profile.CardNumber = card;
            profile.Sheba = sheba;
            profile.ShownOnSite = request.ShownOnSite;
            profile.UpdatedAtUtc = now;

            var saved = await uow.SaveChangesAsync(ct);
            return saved.Success ? Result.Ok() : saved;
        }, cancellationToken);
    }
}

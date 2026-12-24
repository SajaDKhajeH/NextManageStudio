using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Site.BankAccounts;

public record GetBankAccountsQuery : IRequest<List<BankAccountListItemDto>>;

public class GetBankAccountsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetBankAccountsQuery, List<BankAccountListItemDto>>
{
    public async Task<List<BankAccountListItemDto>> Handle(GetBankAccountsQuery request, CancellationToken ct)
    {
        var rows = await (from item in uow.Items.AsNoTracking()
                          where item.CategoryId == (short)Categories.FundAndBank
                          join profile in uow.BankAccountProfiles.AsNoTracking() on item.Id equals profile.ItemId into joined
                          from profile in joined.DefaultIfEmpty()
                          orderby item.Priority, item.Id
                          select new { item.Id, item.Title, item.Active, Profile = profile }).ToListAsync(ct);

        return rows.Select(r => new BankAccountListItemDto
        {
            ItemId = r.Id,
            Title = r.Title,
            ItemActive = r.Active,
            HasDetails = r.Profile is not null,
            OwnerName = r.Profile?.OwnerName,
            CardMasked = BankAccountRules.MaskCard(r.Profile?.CardNumber),
            ShebaMasked = BankAccountRules.MaskSheba(r.Profile?.Sheba),
            ShownOnSite = r.Profile?.ShownOnSite ?? false,
            UpdatedAtUtc = r.Profile?.UpdatedAtUtc
        }).ToList();
    }
}

/// <summary>One account with its full numbers, for the edit form only.</summary>
public record GetBankAccountQuery(long ItemId) : IRequest<Result<BankAccountDto>>;

public class GetBankAccountQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetBankAccountQuery, Result<BankAccountDto>>
{
    public async Task<Result<BankAccountDto>> Handle(GetBankAccountQuery request, CancellationToken ct)
    {
        var item = await uow.Items.AsNoTracking()
            .Where(x => x.Id == request.ItemId && x.CategoryId == (short)Categories.FundAndBank)
            .Select(x => new { x.Id, x.Title }).FirstOrDefaultAsync(ct);
        if (item is null)
            return Result<BankAccountDto>.NotFound(BankAccountRules.NotABankItem);

        var profile = await uow.BankAccountProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.ItemId == item.Id, ct);
        return Result<BankAccountDto>.Ok(new BankAccountDto
        {
            ItemId = item.Id,
            Title = item.Title,
            OwnerName = profile?.OwnerName,
            CardNumber = profile?.CardNumber,
            Sheba = profile?.Sheba,
            ShownOnSite = profile?.ShownOnSite ?? false
        });
    }
}

public record GetBankAccountChangesQuery(long ItemId) : IRequest<Result<List<BankAccountChangeDto>>>;

public class GetBankAccountChangesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetBankAccountChangesQuery, Result<List<BankAccountChangeDto>>>
{
    public async Task<Result<List<BankAccountChangeDto>>> Handle(GetBankAccountChangesQuery request, CancellationToken ct)
    {
        var isBank = await uow.Items.AsNoTracking().AnyAsync(x => x.Id == request.ItemId && x.CategoryId == (short)Categories.FundAndBank, ct);
        if (!isBank)
            return Result<List<BankAccountChangeDto>>.NotFound(BankAccountRules.NotABankItem);

        var rows = await (from c in uow.BankAccountChanges.AsNoTracking()
                          where c.ItemId == request.ItemId
                          join u in uow.Users.AsNoTracking() on c.ChangedByUserId equals u.Id into users
                          from u in users.DefaultIfEmpty()
                          orderby c.ChangedAtUtc descending, c.Id descending
                          select new { Change = c, Name = u == null ? null : u.FirstName + " " + u.LastName }).Take(200).ToListAsync(ct);

        return Result<List<BankAccountChangeDto>>.Ok(rows.Select(r => new BankAccountChangeDto
        {
            ChangedAtUtc = r.Change.ChangedAtUtc,
            ChangedByUserId = r.Change.ChangedByUserId,
            ChangedByName = r.Name,
            ImpersonatedBy = r.Change.ImpersonatedBy,
            IsNew = r.Change.OldShownOnSite is null,
            OldOwnerName = r.Change.OldOwnerName,
            OldCardMasked = BankAccountRules.MaskCard(r.Change.OldCardNumber),
            OldShebaMasked = BankAccountRules.MaskSheba(r.Change.OldSheba),
            OldShownOnSite = r.Change.OldShownOnSite,
            NewOwnerName = r.Change.NewOwnerName,
            NewCardMasked = BankAccountRules.MaskCard(r.Change.NewCardNumber),
            NewShebaMasked = BankAccountRules.MaskSheba(r.Change.NewSheba),
            NewShownOnSite = r.Change.NewShownOnSite
        }).ToList());
    }
}

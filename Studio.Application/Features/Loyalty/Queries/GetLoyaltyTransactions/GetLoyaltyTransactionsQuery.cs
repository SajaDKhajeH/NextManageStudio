using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Loyalty.Queries.GetLoyaltyTransactions;

/// <summary>LoyaltyTransactions.aspx ledger, newest first. <see cref="PageIndex"/> is 1-based.</summary>
public class GetLoyaltyTransactionsQuery : IRequest<Result<PaginatedResultDto<LoyaltyLedgerItemDto>>>
{
    /// <summary>Family title or entry note.</summary>
    public string Search { get; set; }
    /// <summary>credit | points | coupon; empty = all.</summary>
    public string Type { get; set; }
    public long? FamilyId { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetLoyaltyTransactionsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetLoyaltyTransactionsQuery, Result<PaginatedResultDto<LoyaltyLedgerItemDto>>>
{
    public async Task<Result<PaginatedResultDto<LoyaltyLedgerItemDto>>> Handle(GetLoyaltyTransactionsQuery request, CancellationToken ct)
    {
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, LoyaltyRules.MaxPageSize);

        var query = uow.LoyaltyLedgerEntries.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Type))
        {
            if (!LoyaltyRules.TryParseLedgerType(request.Type, out var type))
                return Result<PaginatedResultDto<LoyaltyLedgerItemDto>>.Invalid("نوع تراکنش معتبر نیست");
            query = query.Where(x => x.Type == type);
        }

        if (request.FamilyId.HasValue)
            query = query.Where(x => x.FamilyId == request.FamilyId);

        var search = LoyaltyRules.NormalizeSearch(request.Search);
        if (search != null)
            query = query.Where(x => x.Family.Title.Contains(search) || x.Note.Contains(search));

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderByDescending(x => x.Id)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new { x.Id, x.FamilyId, FamilyTitle = x.Family.Title, x.Type, x.Action, x.Value, x.Note, x.CreationTime })
            .ToListAsync(ct);

        return Result<PaginatedResultDto<LoyaltyLedgerItemDto>>.Ok(new PaginatedResultDto<LoyaltyLedgerItemDto>
        {
            Items = rows.Select(x => new LoyaltyLedgerItemDto
            {
                Id = x.Id,
                FamilyId = x.FamilyId,
                FamilyTitle = x.FamilyTitle,
                Type = LoyaltyRules.Wire(x.Type),
                Action = LoyaltyRules.Wire(x.Action),
                Value = x.Value,
                Note = x.Note,
                Date = x.CreationTime.ToShamsi()
            }).ToList(),
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = total
        });
    }
}

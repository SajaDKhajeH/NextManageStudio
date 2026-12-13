using Studio.Application.Features.Finance.Ledger;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Invoices.Queries.GetInvoices;

public class GetInvoicesQueryHandler(IStudioUnitOfWork uow, CustomerProfile.ICustomerProfileAccess profileAccess)
 : IRequestHandler<GetInvoicesQuery, PaginatedResultDto<InvoiceDto>>
{
    public async Task<PaginatedResultDto<InvoiceDto>> Handle(GetInvoicesQuery request, CancellationToken cancellationToken)
    {
        var fromDate = request.FromDate.ToEnglishNumber();
        var toDate = request.ToDate.ToEnglishNumber();

        var familyId = request.FamilyId ?? 0;

        var invoiceQuery = uow.Invoices
        .AsQueryable();

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            invoiceQuery = invoiceQuery.Where(f =>
            f.Family.Title.Contains(request.SearchText));
        }

        if (!string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
        {
            invoiceQuery = invoiceQuery.Where(f =>
            f.Date.CompareTo(fromDate) >= 0 &&
            f.Date.CompareTo(toDate) <= 0);
        }

        if (familyId > 0)
        {
            invoiceQuery = invoiceQuery.Where(x => x.FamilyId == familyId);
        }

        var totalCount = await invoiceQuery.CountAsync(cancellationToken);
        var items = await invoiceQuery
        .OrderByDescending(x => x.CreationTime)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(i => new InvoiceDto
        {
            Id = i.Id,
            Guid = i.Guid,
            ProjectId = i.ProjectId,
            FamilyId = i.FamilyId,
            FamilyTitle = i.Family.Title,
            InvoiceNumber = i.InvoiceNumber,
            Date = i.Date,
            SumPrice = i.SumPrice + i.TaxPrice,
            FinalPrice = i.FinalPrice,
            SumDiscount = i.SumDiscount,
            FinanStatus = i.Family.Transactions.Sum(t => t.BedPrice - t.BesPrice).ToFinanPrice(),
            DebitPrice = i.Family.Transactions.Sum(t => t.BedPrice - t.BesPrice)
        }).ToListAsync(cancellationToken);

        // Balances come from the Finance V3 ledger, loaded once for all families on this page (no per-row queries).
        var ledgers = await FamilyLedgerReader.LoadManyAsync(uow, items.Select(x => x.FamilyId).ToList(), cancellationToken);
        var canViewProfile = await profileAccess.CanViewAsync(cancellationToken);
        foreach (var item in items)
        {
            item.CanViewCustomerProfile = canViewProfile;
            var ledger = ledgers[item.FamilyId];
            item.InvoiceBalance = Math.Max(0, ledger.Invoice(item.Id)?.Balance ?? 0);
            item.ProjectBalance = Math.Max(0, item.ProjectId is { } projectId
                ? ledger.ProjectBalance(projectId)
                : ledger.NoProjectInvoicesBalance);
            item.TotalBalance = Math.Max(0, ledger.Net);
        }

        return new PaginatedResultDto<InvoiceDto>
        {
            Items = items,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}
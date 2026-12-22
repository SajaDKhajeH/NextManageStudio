using Studio.Shared.Extentions;

namespace Studio.Application.Features.Invoices.Queries.GetInvoicesOfProject;

public class GetAllInvoicesOfProjectQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllInvoicesOfProjectQuery, List<InvoicesOfProjectDto>>
{
    public async Task<List<InvoicesOfProjectDto>> Handle(GetAllInvoicesOfProjectQuery request, CancellationToken ct)
    {
        var invoices = await uow.Invoices
            .Where(x => x.ProjectId != null && x.ProjectId == request.ProjectId)
            .Join(uow.Users, i => i.CreatedById, u => u.Id, (i, u) => new { I = i, U = u })
            .Select(x => new InvoicesOfProjectDto
            {
                Id = x.I.Id,
                Guid = x.I.Guid,
                Date = x.I.Date,
                Code = $"F-{x.I.InvoiceNumber}",
                CreationDateTime = x.I.CreationTime.ToShamsiWithTime(),
                Creator = $"{x.U.FirstName} {x.U.LastName}",
                Price = x.I.SumPrice,
                Discount = x.I.SumDiscount,
                Tax = x.I.TaxPrice,
                FinalPrice = x.I.FinalPrice
            }).ToListAsync(ct);

        // Finance V3: this invoice's own paid / remaining (one ledger load for the project's customer).
        var familyId = await uow.Projects.AsNoTracking().Where(x => x.Id == request.ProjectId).Select(x => (long?)x.FamilyId).SingleOrDefaultAsync(ct);
        if (familyId != null && invoices.Count > 0)
        {
            var ledger = await Finance.Ledger.FamilyLedgerReader.LoadAsync(uow, familyId.Value, ct, withProjects: false);
            foreach (var dto in invoices)
            {
                if (ledger.Invoice(dto.Id) is not { } invoice)
                    continue;
                dto.PaidAmount = invoice.Paid;
                dto.Balance = invoice.Balance;
            }
        }

        return invoices;
    }
}

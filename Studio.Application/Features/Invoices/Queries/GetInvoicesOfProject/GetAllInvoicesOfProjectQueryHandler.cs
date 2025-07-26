using Studio.Shared.Extentions;

namespace Studio.Application.Features.Invoices.Queries.GetInvoicesOfProject;

public class GetAllInvoicesOfProjectQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllInvoicesOfProjectQuery, List<InvoicesOfProjectDto>>
{
    public async Task<List<InvoicesOfProjectDto>> Handle(GetAllInvoicesOfProjectQuery request, CancellationToken cancellationToken)
    {
        var invoices = await uow.Invoices
            .Where(x => x.ProjectId != null && x.ProjectId == request.ProjectId)
            .Join(uow.Users, i => i.CreatedById, u => u.Id, (i, u) => new { I = i, U = u })
            .Select(x => new InvoicesOfProjectDto
            {
                Id = x.I.Id,
                Date = x.I.Date,
                Code = $"F-{x.I.InvoiceNumber}",
                CreationDateTime = x.I.CreationTime.ToShamsiWithTime(),
                Creator = $"{x.U.FirstName} {x.U.LastName}",
                Price = x.I.SumPrice,
                Discount = x.I.SumDiscount,
                Tax = x.I.TaxPrice
            }).ToListAsync(cancellationToken);

        return invoices;
    }
}

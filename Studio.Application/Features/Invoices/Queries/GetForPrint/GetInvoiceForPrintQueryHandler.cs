using static Studio.Application.Features.Invoices.Queries.GetForPrint.GetInvoiceForPrintDto;

namespace Studio.Application.Features.Invoices.Queries.GetForPrint;

public class GetInvoiceForPrintQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetInvoiceForPrintQuery, Result<GetInvoiceForPrintDto>>
{
    public async Task<Result<GetInvoiceForPrintDto>> Handle(GetInvoiceForPrintQuery request, CancellationToken ct)
    {
        var invoice = await uow.Invoices
            .Include(x => x.Project)
            .Include(x => x.Family)
            .Include(x => x.InvoiceDetails)
            .ThenInclude(x => x.Product)
        .Where(x => x.Guid == request.Guid)
        .Select(x => new GetInvoiceForPrintDto
        {
            SumPrice = x.SumPrice,
            DiscountPrice = x.SumDiscount,
            FinalPrice = x.FinalPrice,
            FamilyTitle = x.Family.Title,
            FamilyTel = x.Family.Tel,
            FamilyAddress = x.Family.Address,
            Date = x.Project.ContractDate,
            ProjectStartDate = x.ProjectId == null ? "" : uow.ProjectTimes.Where(pt => pt.ProjectId == x.ProjectId).OrderByDescending(pt => pt.Id).Select(pt => pt.Date).FirstOrDefault(),
            FatherFirstName = x.Family.Father == null ? "" : x.Family.Father.FirstName,
            FatherLastName = x.Family.Father == null ? "" : x.Family.Father.LastName,
            FatherMobile = x.Family.Father == null ? "" : x.Family.Father.Mobile,
            MotherFirstName = x.Family.Mother == null ? "" : x.Family.Mother.FirstName,
            MotherLastName = x.Family.Mother == null ? "" : x.Family.Mother.LastName,
            MotherMobile = x.Family.Mother == null ? "" : x.Family.Mother.Mobile,
            ProjectTypeTitle = string.Join(",", x.Project.ProjectProjectTypes.Select(x => x.ProjectType.Title)),
            Details = x.InvoiceDetails.Select(y => new InvoiceDetailForPrint
            {
                Count = y.Count,
                Desc = y.Product.Title,
                Fee = y.Price,
                Sum = y.SumPrice
            }).ToList()
        }).FirstOrDefaultAsync(ct);
        if (invoice == null)
        {
            return Result<GetInvoiceForPrintDto>.Failed("Invoice not found.");
        }
        return Result<GetInvoiceForPrintDto>.Ok(invoice);
    }
}

namespace Studio.Application.Features.Invoices.Queries.GetForPrint;

public class GetInvoiceForPrintQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetInvoiceForPrintQuery, Result<GetInvoiceForPrintDto>>
{
    public async Task<Result<GetInvoiceForPrintDto>> Handle(GetInvoiceForPrintQuery request, CancellationToken cancellationToken)
    {
        var invoice = await uow.Invoices
        .Where(x => x.Id == request.Id)
        .Select(x => new GetInvoiceForPrintDto
        {
            Date = x.Date,
            PaidPrice = x.PaidPrice,
            DiscountPrice = x.SumDiscount,
            FamilyTitle = x.Family.Title,
            Desc = x.Description
        }).FirstOrDefaultAsync(cancellationToken);
        if (invoice == null)
        {
            return Result<GetInvoiceForPrintDto>.Failed("Invoice with ID {request.Id} not found.");
        }
        return Result<GetInvoiceForPrintDto>.Ok(invoice);
    }
}

namespace Studio.Application.Features.Invoices.Queries.GetInvoice;
public class GetInvoiceQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetInvoiceQuery, Result<GetInvoiceDto>>
{
    public async Task<Result<GetInvoiceDto>> Handle(GetInvoiceQuery request, CancellationToken cancellationToken)
    {
        var invoice = await uow.Invoices
        .Where(x => x.Id == request.Id)
        .Select(x => new GetInvoiceDto
        {
            InvoiceNumber = x.InvoiceNumber,
            FamilyId = x.FamilyId,
            Date = x.Date,
            Desc = x.Description,
            DiscountPercent = x.DiscountPercent,
            StatusId = x.InvoiceStatusId,
            TypePhotographiId = x.TypePhotographyId,
            PhotographerId = x.PhotographerId,
            ForceDesign = x.IsForceDesign,
            NeedEditedPictures = x.NeedEditedPictures,
            InvoiceDetails = x.InvoiceDetails.Select(d => new GetInvoiceDetailDto
            {
                Count = d.Count,
                Desc = d.Description,
                Id = d.Id,
                IsGift = d.IsGift,
                Price = d.Price,
                ProductGroupTitle = d.Product.Group.Title,
                ProductId = d.ProductId,
                ProductTitle = d.Product.Title,
                ShotCount = d.ShotCount
            }).ToList()
        }).FirstOrDefaultAsync(cancellationToken);
        if (invoice == null)
        {
            return Result<GetInvoiceDto>.Failed("فاکتوری با این شناسه یافت نشد!");
        }
        return Result<GetInvoiceDto>.Ok(invoice);
    }
}
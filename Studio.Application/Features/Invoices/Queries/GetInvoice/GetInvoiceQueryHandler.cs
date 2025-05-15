using Studio.Application.Features.Products.Queries.GetProduct;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Invoices.Queries.GetInvoice;
public class GetInvoiceQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetInvoiceQuery, Result<GetInvoiceDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result<GetInvoiceDto>> Handle(GetInvoiceQuery request, CancellationToken cancellationToken)
    {
        var invoice = await _uow.Invoices
        .Where(x => x.Id == request.Id)
        .Select(x => new GetInvoiceDto
        {
            InvoiceNumber = x.InvoiceNumber,
            FamilyId = x.FamilyId,
            Date = x.Date,
            Desc = x.Desc,
            DiscountPercent = x.DiscountPercent,
            StatusId = x.InvoiceStatusId,
            TypePhotographiId = x.TypePhotographyId,
            PhotographerId = x.PhotographerId,
            ForceDesign = x.IsForceDesign,
            OnlyEditedDelivered = x.Delivered,
            InvoiceDetails = x.InvoiceDetails.Select(d => new GetInvoiceDetailDto
            {
                Count = d.Count,
                Desc = d.Desc,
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
            return Result<GetInvoiceDto>.Failed("Invoice with ID {request.Id} not found.");
        }
        return Result<GetInvoiceDto>.Ok(invoice);
    }
}
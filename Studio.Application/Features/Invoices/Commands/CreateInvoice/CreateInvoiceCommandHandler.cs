using Studio.Domain.Entities;

namespace Studio.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommandHandler(IStudioUnitOfWork applicationUnitOfWork)
    : IRequestHandler<CreateInvoiceCommand, Result<Guid>>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<Result<Guid>> Handle(CreateInvoiceCommand request, CancellationToken cancellationToken = default)
    {
        // ایجاد فاکتور اصلی
        var invoice = new Invoice
        {
            FamilyId = request.FamilyId,
            Date = request.Date,
            SumPrice = request.SumPrice,
            SumDiscount = request.SumDiscount,
            TaxPrice = request.TaxPrice,
            TaxPercent = request.TaxPercent,
            PaidPrice = request.PaidPrice,
            DetailCount = request.DetailCount,
            DiscountPercent = request.DiscountPercent,
            Desc = request.Desc,
            IsForceDesign = request.IsForceDesign,
            TypePhotographyId = request.TypePhotographyId,
            PhotographerId = request.PhotographerId,
            DesignerId = request.DesignerId,
            IsGift = request.IsGift,
            IsArchive = request.IsArchive,
            Delivered = request.Delivered,
            CreationTime = DateTime.UtcNow
        };

        // ایجاد جزئیات فاکتور (InvoiceDetails)
        foreach (var detail in request.InvoiceDetails)
        {
            var invoiceDetail = new InvoiceDetail
            {
                Invoice = invoice,
                ProductId = detail.ProductId,
                Price = detail.Price,
                Count = detail.Count,
                SumPrice = detail.Price * detail.Count,
                Desc = detail.Desc,
                BuyPrice = detail.BuyPrice,
                IsGift = detail.IsGift,
                CreationTime = DateTime.UtcNow
            };

            invoice.InvoiceDetails.Add(invoiceDetail);
        }

        _uow.Invoices.Add(invoice);
        var result = await _uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return Result<Guid>.Failure(result.Message);

        return Result<Guid>.Ok(invoice.Id);
    }
}
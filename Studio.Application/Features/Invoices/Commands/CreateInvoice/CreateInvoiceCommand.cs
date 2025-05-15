namespace Studio.Application.Features.Invoices.Commands.CreateInvoice
{
    public record CreateInvoiceCommand(
     Guid FamilyId,
     string Date,
     decimal SumPrice,
     int Status,
     decimal SumDiscount,
     decimal TaxPrice,
     byte TaxPercent,
     decimal PaidPrice,
     byte DetailCount,
     decimal DiscountPercent,
     string Desc,
     bool IsForceDesign,
     Guid? TypePhotographyId,
     Guid? PhotographerId,
     Guid? DesignerId,
     bool IsGift,
     bool IsArchive,
     bool Delivered,
     List<CreateInvoiceDetailRequest> InvoiceDetails
 ) : IRequest<Result<Guid>>;
    public record CreateInvoiceDetailRequest(
    Guid ProductId,
    decimal Price,
    int Count,
    short ShotCount,
    string Desc,
    decimal BuyPrice,
    bool IsGift
);
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Studio.Application.Features.Invoices.Commands.CreateInvoice
{
    public record CreateInvoiceCommand(
     Guid FamilyId,
     string Date,
     decimal SumPrice,
     decimal SumDiscount,
     decimal TaxPrice,
     byte TaxPercent,
     decimal PaidPrice,
     byte DetailCount,
     decimal DiscountPercent,
     string Desc,
     bool IsForceDesign,
     Guid TypePhotographyId,
     Guid PhotographerId,
     Guid DesignerId,
     bool IsGift,
     bool IsArchive,
     bool Delivered,
     List<CreateInvoiceDetailRequest> InvoiceDetails
 ) : IRequest<Result<Guid>>;
    public record CreateInvoiceDetailRequest(
    Guid ProductId,
    decimal Price,
    int Count,
    string Desc,
    decimal BuyPrice,
    bool IsGift
);
}

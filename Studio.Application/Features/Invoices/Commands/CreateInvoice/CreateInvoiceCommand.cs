using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.ValueObjects;
using System.IO.Compression;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Studio.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommand : IRequest<Result<long>>
{
    public long FamilyId { get; set; }
    public string Date { get; set; }
    public decimal SumPrice { get; set; }
    public decimal SumDiscount { get; set; }
    public byte DetailCount { get; set; }
    public string Desc { get; set; }
    public bool IsArchive { get; set; }
    public long? ProjectId { get; set; }
    public List<CreateInvoiceDetailRequest> InvoiceDetails { get; set; }
    public Invoice ToDomain()
    {
        var domain = new Invoice
        {
            FamilyId = FamilyId,
            Date = new PersianDate(Date).Date,
            SumPrice = SumPrice,
            SumDiscount = SumDiscount,
            DetailCount = DetailCount,
            //DiscountPercent = request.DiscountPercent,
            Description = Desc,
            IsArchive = IsArchive,
            ProjectId = ProjectId
        };
        return domain;
    }
}
public record CreateInvoiceDetailRequest(
long ProductId,
decimal Price,
int Count,
string Desc,
decimal BuyPrice
)
{
    public InvoiceDetail ToDomain(Invoice invoice)
    {
        var domain = new InvoiceDetail
        {
            Invoice = invoice,
            ProductId = ProductId,
            Price = Price,
            Count = Count,
            SumPrice = Price * Count,
            Description = Desc,
            BuyPrice = BuyPrice,
        };
        return domain;
    }
}

namespace Studio.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommand : IRequest<Result<Guid>>
{
    public Guid FamilyId { get; set; }
    public string Date { get; set; }
    public decimal SumPrice { get; set; }
    public decimal SumDiscount { get; set; }
    public decimal PaidPrice { get; set; }
    public byte DetailCount { get; set; }
    public string Desc { get; set; }
    public bool IsArchive { get; set; }
    public Guid? ProjectId { get; set; }
    public List<CreateInvoiceDetailRequest> InvoiceDetails { get; set; }
}
public record CreateInvoiceDetailRequest(
Guid ProductId,
decimal Price,
int Count,
string Desc,
decimal BuyPrice
);

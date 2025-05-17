namespace Studio.Application.Features.Invoices.Commands.CreateInvoice
{
    public class CreateInvoiceCommand : IRequest<Result<Guid>>
    {
        public Guid FamilyId { get; set; }
        public string Date { get; set; }
        public decimal SumPrice { get; set; }
        public int Status { get; set; }
        public decimal SumDiscount { get; set; }
        public decimal TaxPrice { get; set; }
        public byte TaxPercent { get; set; }
        public decimal PaidPrice { get; set; }
        public byte DetailCount { get; set; }
        public decimal DiscountPercent { get; set; }
        public string Desc { get; set; }
        public bool IsForceDesign { get; set; }
        public Guid? TypePhotographyId { get; set; }
        public Guid? PhotographerId { get; set; }
        public Guid? DesignerId { get; set; }
        public bool IsGift { get; set; }
        public bool IsArchive { get; set; }
        public bool Delivered { get; set; }
        public List<CreateInvoiceDetailRequest> InvoiceDetails { get; set; }
    }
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

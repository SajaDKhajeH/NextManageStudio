namespace Studio.Application.Features.Payments.Commands.CreatePayment;

public class CreatePaymentCommand : IRequest<Result<long>>
{
    public long? FamilyId { get; set; }
    public long? CashBankId { get; set; }
    public long? ProjectId { get; set; }
    public decimal Price { get; set; }
    public long PayTypeId { get; set; }
    public string TrackingCode { get; set; }
    public string Desc { get; set; }
}

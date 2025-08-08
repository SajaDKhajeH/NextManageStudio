namespace Studio.Application.Features.Payments.Commands.CreatePayment;

public class CreatePaymentCommand : IRequest<Result<Guid>>
{
    public Guid? FamilyId { get; set; }
    public Guid? CashBankId { get; set; }
    public Guid? ProjectId { get; set; }
    public decimal Price { get; set; }
    public Guid PayTypeId { get; set; }
    public string TrackingCode { get; set; }
    public string Desc { get; set; }
}

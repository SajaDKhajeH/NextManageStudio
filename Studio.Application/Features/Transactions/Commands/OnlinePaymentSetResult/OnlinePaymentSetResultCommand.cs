namespace Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult;

public class OnlinePaymentSetResultCommand : IRequest<Result<OnlinePaymentSetResultDto>>
{
    public string Transaction { get; set; }
    public string Authority { get; set; }
    public string Status { get; set; }

}
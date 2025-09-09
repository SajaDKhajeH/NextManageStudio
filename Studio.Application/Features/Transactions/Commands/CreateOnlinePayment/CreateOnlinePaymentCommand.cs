using Studio.Application.Features.ShortUrl.Commands;

namespace Studio.Application.Features.Transactions.Commands.CreateOnlinePayment;

public sealed class CreateOnlinePaymentCommand : IRequest<Result<string>>
{
    public string Token { get; set; }
    public ClickInfoDto ClickInfo { get; set; }
}
using Studio.Application.Features.ShortUrl.Commands;

namespace Studio.Application.Features.Transactions.Commands.CustomerCreateOnlinePayment;

public sealed class CustomerCreateOnlinePaymentCommand : IRequest<Result<string>>
{
    public ClickInfoDto ClickInfo { get; set; }
}

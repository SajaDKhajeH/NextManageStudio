using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Services.Payments.PG.NovinArian;
using Studio.Infrastructure.Services.Payments.PG.Zarinpal;

namespace Studio.Infrastructure.Services.Payments;

public class PaymentGatewaySelector : IPaymentGatewaySelector
{
    private readonly NovinPaymentGateway _novin;
    private readonly ZarinpalPaymentGateway _zarinpal;

    public PaymentGatewaySelector(
        NovinPaymentGateway novin,
        ZarinpalPaymentGateway zarinpal)
    {
        _novin = novin;
        _zarinpal = zarinpal;
    }

    public IPaymentGateway GetGateway(string name)
    {
        return name switch
        {
            "Novin" => _novin,
            "Zarinpal" => _zarinpal,
            _ => throw new Exception("درگاه پرداخت برای این تننت تنظیم نشده")
        };
    }
}
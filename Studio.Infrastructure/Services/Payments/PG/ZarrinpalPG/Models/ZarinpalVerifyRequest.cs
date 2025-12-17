namespace Studio.Infrastructure.Services.Payments.PG.Zarinpal.Models;

public class ZarinpalVerifyRequest
{
    public string MerchantId { get; set; }
    public long Amount { get; set; }
    public string Authority { get; set; }
}
namespace Studio.Infrastructure.Services.Payments.PG.Zarinpal.Models;

public class ZarinpalBeginRequest
{
    public string MerchantId { get; set; }
    public long Amount { get; set; }
    public string CallbackUrl { get; set; }
    public string Description { get; set; }
    public object Metadata { get; set; }
}
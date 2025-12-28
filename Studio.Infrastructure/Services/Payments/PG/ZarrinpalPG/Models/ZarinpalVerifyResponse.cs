namespace Studio.Infrastructure.Services.Payments.PG.Zarinpal.Models;

public class ZarinpalVerifyResponse
{
    public ZarinpalVerifyResponseData Data { get; set; }
    public ZarinpalError Errors { get; set; }
}

public class ZarinpalVerifyResponseData
{
    public int Code { get; set; }
    public long RefId { get; set; }
}
namespace Studio.Infrastructure.Services.Payments.PG.Zarinpal.Models;

public class ZarinpalBeginResponse
{
    public ZarinpalBeginResponseData Data { get; set; }
    public ZarinpalError Errors { get; set; }
}

public class ZarinpalBeginResponseData
{
    public int Code { get; set; }
    public string Authority { get; set; }
    public int Fee { get; set; }
}

public class ZarinpalError
{
    public int Code { get; set; }
    public string Message { get; set; }
}
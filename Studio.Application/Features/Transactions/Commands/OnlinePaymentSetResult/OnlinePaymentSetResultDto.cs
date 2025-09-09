namespace Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult;

public class OnlinePaymentSetResultDto
{
    public string RefId { get; set; }
    public string Code { get; set; }
    public string ResponseContent { get; set; }
    public string DateTime { get; set; }
    public string Transaction { get; set; }
    public string Description { get; set; }
    public string Price { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; }
    public bool IsFromWebsite { get; set; }
}
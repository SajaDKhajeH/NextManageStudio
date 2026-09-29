namespace Studio.Application.Common.Interfaces;

public interface ISmsSender
{
    Task<Result<SendSmsResult>> SendSmsAsync(
        int tenantId,
        string receiver,
        string text,
        CancellationToken ct);
    Task<Result<SendSmsResult>> SendSmsOTPAsync(
    int tenantId,
    string receiver,
    string text,
    CancellationToken ct);
}
public class SendSmsResult
{
    public string MessageId { get; set; }
    public decimal Cost { get; set; }
}

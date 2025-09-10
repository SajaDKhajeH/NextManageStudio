namespace Studio.Application.Common.Interfaces;

public interface ISmsSender
{
    Task<Result<SendSmsResult>> SendSmsAsync(string receiver, string text,CancellationToken cancellationToken);
}
public class SendSmsResult
{
    public string MessageId { get; set; }
    public decimal Cost { get; set; }
}

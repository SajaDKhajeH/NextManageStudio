namespace Studio.Application.Common.Interfaces;

public interface ISmsSender
{
    Task<Result> SendSmsAsync(string receiver, string text);
}

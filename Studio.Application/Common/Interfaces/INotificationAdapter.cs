namespace Studio.Application.Common.Interfaces;

public interface INotificationAdapter
{
    Task<Result> SendAsync(string receiver, string text);
}

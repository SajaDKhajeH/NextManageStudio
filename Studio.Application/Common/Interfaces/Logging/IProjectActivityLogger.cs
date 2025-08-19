namespace Studio.Application.Common.Interfaces.Logging;

public interface IProjectActivityLogger
{
    Task LogAsync(
        Guid projectId,
        string action,
        string message,
        bool isSuccess,
        CancellationToken cancellationToken = default
    );
}

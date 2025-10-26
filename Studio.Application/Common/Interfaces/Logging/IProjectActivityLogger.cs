using Studio.Domain.Enums;

namespace Studio.Application.Common.Interfaces.Logging;

public interface IProjectActivityLogger
{
    Task LogAsync(
        long projectId,
        string message,
        LogTypes logType,
        bool isSuccess,
        CancellationToken ct = default
    );
}

using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Services.Logging;

public class ProjectActivityLogger(IStudioUnitOfWork uow, ICurrentUserService currentUser)
    : IProjectActivityLogger
{
    public async Task LogAsync(
        long projectId,
        string message,
        LogTypes logType,
        bool isSuccess,
        CancellationToken ct)
    {
        uow.ProjectLogs.Add(new ProjectLog
        {
            ProjectId = projectId,
            Text = message,
            IsSuccess = isSuccess,
            CreatedById = currentUser.UserId,
            CreationTime = DateTime.UtcNow,
            LogType = logType
        });

        await uow.SaveChangesAsync(ct);
    }
}
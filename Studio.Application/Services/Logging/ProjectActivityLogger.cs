using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Services.Logging;

public class ProjectActivityLogger(IStudioUnitOfWork uow, ICurrentUserService currentUser)
    : IProjectActivityLogger
{
    public async Task LogAsync(long projectId, string action, string message, bool isSuccess, CancellationToken cancellationToken)
    {
        uow.ProjectLogs.Add(new ProjectLog
        {
            ProjectId = projectId,
            Action = action,
            Text = message,
            IsSuccess = isSuccess,
            CreatedById = currentUser.UserId,
            CreationTime = DateTime.UtcNow
        });

        await uow.SaveChangesAsync(cancellationToken);
    }
}
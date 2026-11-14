using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Services.Logging;

/// <summary>
/// Writes project activity (audit) entries in its <b>own</b> short-lived scope and unit of work (APP-001).
/// <list type="bullet">
/// <item>It never touches the calling handler's change tracker: it cannot commit a half-finished command, re-run a save
/// that already failed, or leave a broken log row tracked for the handler's next save.</item>
/// <item>Failure entries persist even though the command itself fails — the purpose of an audit trail.</item>
/// <item>Entries for a project that does not exist (e.g. "project not found") go to the application log as a warning
/// instead of an insert that would violate the foreign key.</item>
/// <item>A failed write is logged, never thrown: auditing must not break the business operation.</item>
/// </list>
/// The new scope resolves the same tenant and user from the current HTTP request. Callers must not hold an open
/// transaction with pending changes to the project row while logging (none do), or the insert would wait on it.
/// </summary>
public class ProjectActivityLogger(
    IServiceScopeFactory scopeFactory,
    ICurrentUserService currentUser,
    ILogger<ProjectActivityLogger> logger)
    : IProjectActivityLogger
{
    public async Task LogAsync(
        long projectId,
        string message,
        LogTypes logType,
        bool isSuccess,
        CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();

            if (!await uow.Projects.AnyAsync(x => x.Id == projectId, ct))
            {
                logger.LogWarning("Project activity for unknown project {ProjectId} ({LogType}, success {IsSuccess}): {Message}",
                    projectId, logType, isSuccess, message);
                return;
            }

            uow.ProjectLogs.Add(new ProjectLog
            {
                ProjectId = projectId,
                Text = message,
                IsSuccess = isSuccess,
                CreatedById = currentUser.UserId,
                CreationTime = DateTime.Now,
                LogType = logType
            });

            var saved = await uow.SaveChangesAsync(ct);
            if (!saved.Success)
                logger.LogWarning("Could not write project activity for project {ProjectId}: {Error}", projectId, saved.Message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not write project activity for project {ProjectId}", projectId);
        }
    }
}

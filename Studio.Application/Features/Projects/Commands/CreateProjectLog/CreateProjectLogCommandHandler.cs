using Studio.Application.Common.Interfaces.Logging;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Commands.CreateProjectLog;

public class CreateProjectLogCommandHandler(
IStudioUnitOfWork uow,
IProjectActivityLogger activityLogger,
    Features.Projects.IProjectAccessService projectAccess
) : IRequestHandler<CreateProjectLogCommand, Result>
{
    public async Task<Result> Handle(CreateProjectLogCommand request, CancellationToken ct)
    {
        // SEC-P04: project-type access (explicit deny, Admins unrestricted) — same rule for every project command.
        foreach (var projectId in new[] { request.ProjectId })
        {
            var access = await projectAccess.CanAccessProjectAsync(projectId, ct);
            if (!access.Success)
                return access;
        }

        var exists = await uow.Projects
            .Where(x => x.Id == request.ProjectId)
            .AnyAsync(ct);

        if (!exists)
        {
            var msg = "پروژه‌ای با این شناسه یافت نشد";
            return Result.Failed(msg);
        }

        await activityLogger.LogAsync(
            request.ProjectId,
            request.Text,
            LogTypes.ManualLog,
            true,
            ct);
        return Result.Ok();
    }

}
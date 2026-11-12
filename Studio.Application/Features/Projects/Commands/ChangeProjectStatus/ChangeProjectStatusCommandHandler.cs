using Studio.Application.Common.Interfaces.Logging;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Commands.ChangeProjectStatus;

public class ChangeProjectStatusCommandHandler(
    IStudioUnitOfWork uow,
    IProjectActivityLogger activityLogger,
    Features.Projects.IProjectAccessService projectAccess
) : IRequestHandler<ChangeProjectStatusCommand, Result>
{
    public async Task<Result> Handle(ChangeProjectStatusCommand request, CancellationToken ct)
    {
        // SEC-P04: project-type access (explicit deny, Admins unrestricted) — same rule for every project command.
        foreach (var projectId in new[] { request.Id })
        {
            var access = await projectAccess.CanAccessProjectAsync(projectId, ct);
            if (!access.Success)
                return access;
        }

        var project = await uow.Projects
            .Where(x => x.Id == request.Id)
            .SingleOrDefaultAsync(ct);

        if (project == null)
        {
            var msg = "پروژه‌ای با این شناسه یافت نشد";
            await LogAsync(request.Id, msg, false, ct);
            return Result.Failed(msg);
        }

        if (project.StatusId == request.StatusId)
        {
            var msg = "پروژه در همین وضعیت است";
            await LogAsync(request.Id, msg, false, ct);
            return Result.Failed(msg);
        }

        project.StatusId = request.StatusId;

        var newStatusTitle = await uow.ProjectStatuses
            .Where(x => x.Id == request.StatusId)
            .Select(x => x.Title)
            .SingleAsync(ct);
        
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            var msg = result.Message;
            await LogAsync(request.Id, msg, false, ct);
            return Result.Failed(msg);
        }

        await LogAsync(request.Id, $"وضعیت پروژه به {newStatusTitle} تغییر کرد", true, ct);
        return Result.Ok();
    }

    private async Task LogAsync(long projectId, string msg, bool isSuccess, CancellationToken ct)
    {
        await activityLogger.LogAsync(
            projectId,
            msg,
            LogTypes.ProjectStatusChange,
            isSuccess,
            ct);
    }
}
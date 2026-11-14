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
            // APP-106: no activity-log row for a project that does not exist.
            return Result.NotFound("پروژه‌ای با این شناسه یافت نشد");
        }

        var status = await uow.ProjectStatuses
            .Where(x => x.Id == request.StatusId)
            .SingleOrDefaultAsync(ct);
        if (status == null)
        {
            return Result.NotFound("وضعیت انتخاب‌شده یافت نشد");
        }

        // APP-106: same-status, FailedFinished (needs a reason → /Project/Failed) and inactive targets are refused by
        // the entity; leaving the failed state clears the failed fields.
        var transitionError = project.ChangeStatus(status);
        if (transitionError != null)
        {
            await LogAsync(request.Id, transitionError, false, ct);
            return Result.Invalid(transitionError);
        }

        var newStatusTitle = status.Title;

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
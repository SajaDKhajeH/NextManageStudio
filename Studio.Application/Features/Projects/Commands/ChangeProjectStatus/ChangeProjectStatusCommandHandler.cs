using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.ProjectReturns;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Commands.ChangeProjectStatus;

public class ChangeProjectStatusCommandHandler(
    IStudioUnitOfWork uow,
    IProjectActivityLogger activityLogger,
    Features.Projects.IProjectAccessService projectAccess,
    ICurrentTenantService tenantService,
    ProjectReturnRecorder returns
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

        var tenantId = tenantService.CurrentTenant.TenantId;
        string newStatusTitle = null, returnText = null;

        // The lock lets two people moving the same project take turns.
        var result = await uow.ExecuteInTransactionAsync<Result>(async txCt =>
        {
            await uow.AcquireExclusiveLockAsync($"project-status:{tenantId}:{request.Id}", txCt);

            var project = await uow.Projects
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(txCt);

            if (project == null)
                // APP-106: no activity-log row for a project that does not exist.
                return Result.NotFound("پروژه‌ای با این شناسه یافت نشد");

            var status = await uow.ProjectStatuses
                .Where(x => x.Id == request.StatusId)
                .SingleOrDefaultAsync(txCt);
            if (status == null)
                return Result.NotFound("وضعیت انتخاب‌شده یافت نشد");
            newStatusTitle = status.Title;
            var wasFailed = project.IsFailed;
            var previous = await uow.ProjectStatuses.AsNoTracking().SingleOrDefaultAsync(x => x.Id == project.StatusId, txCt);

            // APP-106: same-status, FailedFinished (needs a reason → /Project/Failed) and inactive targets are refused by
            // the entity; leaving the failed state clears the failed fields.
            var transitionError = project.ChangeStatus(status);
            if (transitionError != null)
                return Result.Invalid(transitionError);

            // Reopening a failed project is not a step back.
            if (!wasFailed && previous != null && status.Priority < previous.Priority)
            {
                var added = await returns.AddAsync(project.Id, ProductionTransitionKind.ProjectStatus,
                    new(previous.Id, previous.Title, previous.Priority), new(status.Id, status.Title, status.Priority), request.Return, txCt);
                if (!added.Success)
                    return added;
                returnText = added.Data;
            }
            else
                await returns.MovedForwardAsync(project.Id, ProductionTransitionKind.ProjectStatus, status.Priority,
                    status.StepKey == Domain.Enums.ProjectStatuses.SuccessFinished, txCt);

            return await uow.SaveChangesAsync(txCt);
        }, ct);

        if (!result.Success)
        {
            if (newStatusTitle != null)
                await LogAsync(request.Id, result.Message, false, ct);
            return result;
        }

        if (returnText != null)
            await activityLogger.LogAsync(request.Id, returnText, LogTypes.StageReturn, true, ct);
        else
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
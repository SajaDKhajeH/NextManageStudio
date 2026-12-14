using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Execution;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Commands.ChangeProjectStatus;

public class ChangeProjectStatusCommandHandler(
    IStudioUnitOfWork uow,
    IProjectActivityLogger activityLogger,
    Features.Projects.IProjectAccessService projectAccess,
    ICurrentTenantService tenantService,
    ICurrentUserService currentUser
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
        string newStatusTitle = null;

        // The status and the confirmed activities commit together; the lock keeps two changes from confirming twice.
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

            // APP-106: same-status, FailedFinished (needs a reason → /Project/Failed) and inactive targets are refused by
            // the entity; leaving the failed state clears the failed fields. Probed first: confirmations are checked
            // against the status the project is still in.
            var transitionError = new Domain.Entities.Projects.Project { StatusId = project.StatusId, IsFailed = project.IsFailed }
                .ChangeStatus(status);
            if (transitionError != null)
                return Result.Invalid(transitionError);

            var confirmed = await ExecutionTransition.ConfirmAsync(uow, tenantId, currentUser, project, status,
                request.TransitionToken, request.ActivityConfirmations, txCt);
            if (!confirmed.Success)
                return confirmed;

            project.ChangeStatus(status);
            return await uow.SaveChangesAsync(txCt);
        }, ct);

        if (!result.Success)
        {
            if (newStatusTitle != null)
                await LogAsync(request.Id, result.Message, false, ct);
            return result;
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
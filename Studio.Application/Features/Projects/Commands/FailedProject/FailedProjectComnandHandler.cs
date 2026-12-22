using Studio.Application.Features.Projects.Events;
using Studio.Domain.Events;

namespace Studio.Application.Features.Projects.Commands.FailedProject;

public class FailedProjectCommandHandler(
    IStudioUnitOfWork uow,
    IDomainEventDispatcher domainEventDispatcher,
    Features.Projects.IProjectAccessService projectAccess
    ) : IRequestHandler<FailedProjectCommand, Result>
{
    public async Task<Result> Handle(FailedProjectCommand request, CancellationToken ct)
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
            return Result.NotFound("پروژه ای با این شناسه یافت نشد");
        }

        // APP-106: the transitions and their invariants live on the entity.
        if (!request.IsFailed)
        {
            // Un-fail: back to the first active, non-failed status (was: left in FailedFinished with IsFailed = false).
            var reopenStatus = await uow.ProjectStatuses
                .Where(x => x.Active && x.StepKey != Domain.Enums.ProjectStatuses.FailedFinished)
                .OrderBy(x => x.Priority)
                .FirstOrDefaultAsync(ct);
            if (reopenStatus == null)
                return Result.Invalid("لطفاً ابتدا وضعیت های پروژه را تعریف کنید!");

            // Reopening enters a status too: it must not be a way around a required confirmation.
            if (await Features.Execution.ExecutionCapabilities.IsEnabledAsync(uow, project.TenantId, ct)
                && (await Features.Execution.ExecutionTransition.BuildAsync(uow, project.TenantId, project, reopenStatus.Id, ct))
                    .Slots.Any(x => x.Required && !x.Completed))
                return Result.Invalid("بازگرداندن این پروژه نیاز به تأیید انجام‌دهنده دارد؛ از تغییر وضعیت پروژه استفاده کنید");

            var reopenError = project.ReopenFromFailed(reopenStatus);
            if (reopenError != null)
                return Result.Invalid(reopenError);

            var reopened = await uow.SaveChangesAsync(ct);
            return reopened.Success ? Result.Ok() : reopened;
        }

        if (!request.FailedReasonId.HasValue)
        {
            return Result.Invalid("لطفاً ابتدا علت عدم موفقیت پروژه را مشخص کنید");
        }

        var failedStatus = await uow.ProjectStatuses
            .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.FailedFinished)
            .OrderBy(x => x.Priority)
            .FirstOrDefaultAsync(ct);
        if (failedStatus == null)
        {
            return Result.Invalid("وضعیت «پایان ناموفق» برای پروژه‌ها تعریف نشده است");
        }

        var failError = project.MarkFailed(failedStatus, request.FailedReasonId.Value, request.Desc);
        if (failError != null)
        {
            return Result.Conflict(failError);
        }

        var familyTitle = await uow.Projects
            .Where(x => x.Id == request.Id)
            .Select(x => x.Family.Title)
            .SingleOrDefaultAsync(ct);

        project.AddDomainEvent(new FailedProjectEvent
        {
            ProjectId = request.Id,
            FailedReasonId = request.FailedReasonId,
            FamilyTitle = familyTitle
        });

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            project.ClearDomainEvents();
            return Result.Failed(result.Message);
        }

        await domainEventDispatcher.DispatchEventsAsync(project.DomainEvents, ct);
        project.ClearDomainEvents();

        return Result.Ok();
    }
}


using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Projects;

namespace Studio.Application.Features.Execution;

/// <summary>Side-effect free: what the status change dialog has to ask before <c>/Project/ChangeStatus</c>.</summary>
public record PrepareStatusTransitionCommand(long ProjectId, long TargetStatusId) : IRequest<Result<PrepareStatusTransitionDto>>;

public class PrepareStatusTransitionCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService tenantService,
    IProjectAccessService projectAccess) : IRequestHandler<PrepareStatusTransitionCommand, Result<PrepareStatusTransitionDto>>
{
    public async Task<Result<PrepareStatusTransitionDto>> Handle(PrepareStatusTransitionCommand request, CancellationToken ct)
    {
        var access = await projectAccess.CanAccessProjectAsync(request.ProjectId, ct);
        if (!access.Success)
            return access.Failed<PrepareStatusTransitionDto>();
        var project = await uow.Projects.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.ProjectId, ct);
        if (project == null)
            return Result<PrepareStatusTransitionDto>.NotFound("پروژه‌ای با این شناسه یافت نشد");
        var status = await uow.ProjectStatuses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.TargetStatusId, ct);
        if (status == null)
            return Result<PrepareStatusTransitionDto>.NotFound("وضعیت انتخاب‌شده یافت نشد");

        // The same refusals the change itself would give, before anyone fills in the dialog.
        var probe = new Domain.Entities.Projects.Project { StatusId = project.StatusId, IsFailed = project.IsFailed };
        var refused = probe.ChangeStatus(status);
        if (refused != null)
            return Result<PrepareStatusTransitionDto>.Invalid(refused);

        return Result<PrepareStatusTransitionDto>.Ok(await ExecutionTransition.BuildAsync(
            uow, tenantService.CurrentTenant.TenantId, project, status.Id, ct));
    }
}

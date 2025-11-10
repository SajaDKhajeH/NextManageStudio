using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Projects.Events;
using Studio.Domain.Events;

namespace Studio.Application.Features.Projects.Commands.SubmitProject;

public class SubmitProjectCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService,
    IDomainEventDispatcher domainEventDispatcher
    ) : IRequestHandler<SubmitProjectCommand, Result>
{
    public async Task<Result> Handle(SubmitProjectCommand request, CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;
        var project = await uow.Projects
            .IgnoreQueryFilters()
            .Where(x => x.Deleted == false && x.TenantId == tenantId && x.Id == request.Id)
            .SingleOrDefaultAsync(ct);

        if (project == null)
        {
            return Result.Failed("پروژه ای با این شناسه یافت نشد!");
        }

        if (project.SubmitStatus == Domain.Enums.ProjectSubmitStatus.Submitted)
        {
            return Result.Ok();
        }

        project.SubmitStatus = Domain.Enums.ProjectSubmitStatus.Submitted;

        project.AddDomainEvent(new CreateOrUpdateProjectEvent
        {
            IsCreate = true,
            StartDate = project.StartDate,
            ProjectId = project.Id
        });
        
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            project.ClearDomainEvents();
        }
        
        await domainEventDispatcher.DispatchEventsAsync(project.DomainEvents, ct);
        project.ClearDomainEvents();
        
        return result;
    }
}
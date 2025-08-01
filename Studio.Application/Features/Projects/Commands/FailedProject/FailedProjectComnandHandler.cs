using Studio.Application.Features.Projects.Events;
using Studio.Domain.Events;

namespace Studio.Application.Features.Projects.Commands.FailedProject;

public class FailedProjectCommandHandler(IStudioUnitOfWork uow, IDomainEventDispatcher domainEventDispatcher) : IRequestHandler<FailedProjectCommand, Result>
{
    public async Task<Result> Handle(FailedProjectCommand request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(cancellationToken);

        if (project == null)
        {
            return Result.Failed("پروژه ای با این شناسه یافت نشد");
        }

        if (request.IsFailed && project.IsFailed)
        {
            return Result.Failed("این پروژه قبلاً ناموفق شده");
        }

        if (request.IsFailed && !request.FailedReasonId.HasValue)
        {
            return Result.Failed("لطفاً ابتدا علت عدم موفقیت پروژه را مشخص کنید");
        }

        project.StatusId = uow.ProjectStatuses
            .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.FailedFinished)
            .Select(x => x.Id)
            .Single();

        project.FailedReasonId = request.FailedReasonId;
        project.FailedDesc = request.Desc;
        project.IsFailed = request.IsFailed;

        uow.Projects.Update(project);

        var familyTitle = await uow.Projects
            .Where(x => x.Id == request.Id)
            .Select(x => x.Family.Title)
            .SingleOrDefaultAsync(cancellationToken);

        project.AddDomainEvent(new FailedProjectEvent
        {
            FailedReasonId = request.FailedReasonId,
            FamilyTitle = familyTitle
        });

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            project.ClearDomainEvents();
            return Result.Failed(result.Message);
        }

        await domainEventDispatcher.DispatchEventsAsync(project.DomainEvents);
        project.ClearDomainEvents();

        return Result.Ok();
    }
}


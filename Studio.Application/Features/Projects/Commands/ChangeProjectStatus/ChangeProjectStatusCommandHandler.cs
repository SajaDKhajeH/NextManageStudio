namespace Studio.Application.Features.Projects.Commands.ChangeProjectStatus;

public class ChangeProjectStatusCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<ChangeProjectStatusCommand, Result>
{
    public async Task<Result> Handle(ChangeProjectStatusCommand request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(cancellationToken);

        if (project == null)
        {
            return Result.Failed("پروژه ای با این شناسه یافت نشد");
        }

        if (project.StatusId == request.StatusId)
        {
            return Result.Failed("پروژه در همین وضعیت است");
        }

        //var projectStatus = await uow.ProjectStatuses.Where(x => x.Id == request.StatusId).SingleAsync(cancellationToken);

        //if (projectStatus.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking)
        //{
        //}

        project.StatusId = request.StatusId;

        uow.Projects.Update(project);


        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return Result.Failed(result.Message);
        }
        return Result.Ok();
    }
}

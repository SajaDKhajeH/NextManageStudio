namespace Studio.Application.Features.ProjectStatuses.Commands.DeleteProjectStatus;

public class DeleteProjectStatusCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteProjectStatusCommand, Result>
{
    public async Task<Result> Handle(DeleteProjectStatusCommand request, CancellationToken cancellationToken)
    {
        var projectStatus = await uow.ProjectStatuses
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(cancellationToken);

        if (projectStatus == null)
        {
            return Result<long>.Failed("موردی با این شناسه یافت نشد");
        }
        var hasProjectWithThisStatus = await uow.Projects
                     .Where(x => x.StatusId == request.Id)
                     .AnyAsync(cancellationToken);

        if (hasProjectWithThisStatus)
        {
            return Result<long>.Failed("ابتدا تکلیف پروژه هایی که با این نوع ثبت شده اند را مشخص کنید");
        }

        uow.ProjectStatuses.Remove(projectStatus);

        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}

using Studio.Application.Features.Projects.Commands.CreateProject;

namespace Studio.Application.Features.Projects.Queries.GetProject;

public class GetProjectQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetProjectQuery, Result<CreateProjectCommand>>
{
    public async Task<Result<CreateProjectCommand>> Handle(GetProjectQuery request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects
        .Where(x => x.Id == request.Id)
        .Select(x => new CreateProjectCommand
        {
            FamilyId = x.FamilyId,
            ProjectTypeId = x.ProjectTypeId,
            ProjectTitle = x.Title,
            StartDate = x.StartDate,
            EndDate = x.EndDate,
            IsForce = x.IsForce,
            DesignerId = x.DesginerId,
            PhotoBaseDir = x.PicturesDirectory,
            EditorId = x.EditorId,
            VideoBaseDir = x.VideosDirectory
        }).FirstOrDefaultAsync(cancellationToken);
        if (project == null)
        {
            return Result<CreateProjectCommand>.Failed("پروژه با این شناسه یافت نشد!");
        }
        return Result<CreateProjectCommand>.Ok(project);
    }
}

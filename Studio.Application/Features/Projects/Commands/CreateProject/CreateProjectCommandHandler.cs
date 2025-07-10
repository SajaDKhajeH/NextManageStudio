using Studio.Domain.Entities.Projects;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateProjectCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        var startDate = new PersianDate(request.StartDate);
        var project = new Project
        {
            Title = request.Title,
            FamilyId = request.FamilyId,
            StartDate = startDate.Date,
            StartDateMiladi = startDate.MiladiDate.Value,
            PicturesDirectory = request.PicturesDirectory,
            VideosDirectory = request.VideosDirectory,
            IsForce = request.IsForce,
            StatusId = Guid.Empty,
            DesginerId = request.DesignerId, 
            EditorId = request.EditorId,    
        };

        uow.Projects.Add(project);
        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
            return result.Failed<Guid>();

        return Result<Guid>.Ok(project.Id);
    }
}

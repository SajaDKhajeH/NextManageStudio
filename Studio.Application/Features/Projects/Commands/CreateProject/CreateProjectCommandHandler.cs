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

        if (request.CheckListItems?.Any() ?? false)
        {
            var itemsIds = request.CheckListItems.Select(x => x.ItemId).ToArray();
            var items = uow.Items.Where(x => itemsIds.Contains(x.Id)).ToList();
            project.CheckList = request.CheckListItems.Select(x => new ProjectCheckListItem
            {
                ItemId = x.ItemId,
                Priority = items.Single(y => y.Id == x.ItemId).Priority,
                Title = items.Single(y => y.Id == x.ItemId).Title,
                IsDone = x.IsDone,  
                Description = x.Description
            }).ToList();
        }

        uow.Projects.Add(project);

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
            return result.Failed<Guid>();

        return Result<Guid>.Ok(project.Id);
    }
}

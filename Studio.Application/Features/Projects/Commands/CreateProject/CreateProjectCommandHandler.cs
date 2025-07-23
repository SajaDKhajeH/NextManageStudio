using Studio.Domain.Entities.Projects;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateProjectCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        var projectStatusId = await uow.ProjectStatuses
            .OrderBy(x => x.Priority)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (projectStatusId == Guid.Empty)
        {
            return Result<Guid>.Failed("لطفاً ابتدا وضعیت های پروژه را تعریف کنید!");
        }

        var startDate = new PersianDate(request.StartDate);
        var endDate = new PersianDate(request.EndDate);
        var project = new Project
        {
            Title = request.ProjectTitle,
            FamilyId = request.FamilyId,
            StartDate = startDate.Date,
            StartDateMiladi = startDate.MiladiDate.Value,
            EndDate = endDate.Date,
            EndDateMiladi = endDate.MiladiDate.Value,
            PicturesDirectory = request.PhotoBaseDir,
            VideosDirectory = request.VideoBaseDir,
            IsForce = request.IsForce,
            StatusId = projectStatusId,
            DesginerId = request.DesignerId,
            EditorId = request.EditorId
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
        if (request.Materials?.Any() ?? false)
        {
            project.Materials = request.Materials.Select(x => new ProjectExpense
            {
                Description = x.Desc,
                Id = x.Id,
                ItemId = x.Material.Id,
                Title = x.Material.Title,
                Price = x.Expense
            }).ToList();
        }

        if (request.Locations?.Any() ?? false)
        {
            project.Locations = request.Locations.Select(x => new ProjectExpense
            {
                Description = x.Desc,
                Id = x.Id,
                ItemId = x.Location.Id,
                Title = x.Location.Title,
                Price = x.Expense
            }).ToList();
        }

        if (request.Photos?.Any() ?? false)
        {
            project.Pictures = request.Photos.Select(x => new ProjectFile
            {
                Description = x.Desc,
                Id = x.Id,
                Title = x.Code,
                WorkerId = x.Grapher
            }).ToList();
        }


        if (request.Videos?.Any() ?? false)
        {
            project.Videos = request.Videos.Select(x => new ProjectFile
            {
                Description = x.Desc,
                Id = x.Id,
                Title = x.Code,
                WorkerId = x.Grapher
            }).ToList();
        }

        uow.Projects.Add(project);

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
            return result.Failed<Guid>();

        return Result<Guid>.Ok(project.Id);
    }
}

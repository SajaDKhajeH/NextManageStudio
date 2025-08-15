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
            Id = Guid.NewGuid(),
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
            EditorId = request.EditorId,
            ProjectTypeId = request.ProjectTypeId
        };

        if (request.CheckList?.Any() ?? false)
        {
            project.CheckList = request.CheckList.Select(x => new ProjectCheckListItem
            {
                ParentId = project.Id,
                ItemId = x.ItemId,
                Priority = x.Priority,
                Title = x.Title,
            }).ToList();
        }
        if (request.Materials?.Any() ?? false)
        {
            project.Materials = request.Materials.Select(x => new ProjectExpense
            {
                Description = x.Desc,
                Id = x.Id ?? Guid.NewGuid(),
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
                Id = x.Id ?? Guid.NewGuid(),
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
                Id = x.Id ?? Guid.NewGuid(),
                Title = x.Code,
                WorkerId = x.Worker.Id
            }).ToList();
        }


        if (request.Videos?.Any() ?? false)
        {
            project.Videos = request.Videos.Select(x => new ProjectFile
            {
                Description = x.Desc,
                Id = x.Id ?? Guid.NewGuid(),
                Title = x.Code,
                WorkerId = x.Worker.Id
            }).ToList();
        }

        uow.Projects.Add(project);

        if (request.ScheduleId.HasValue)
        {
            var schedule = uow.Schedules.Where(x => x.Id == request.ScheduleId.Value).Single();
            schedule.ProjectId = project.Id;
            uow.Schedules.Update(schedule);
        }
        LogCreateProject(project);
        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
            return result.Failed<Guid>();

        return Result<Guid>.Ok(project.Id);
    }

    private void LogCreateProject(Project project)
    {
        uow.ProjectLogs.Add(new ProjectLog
        {
            ProjectId = project.Id,
            ProjectStatusId = project.StatusId,
            Text = $"ایجاد پروژه {project.Title}"
        });
    }
}

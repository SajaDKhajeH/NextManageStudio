using Studio.Domain.Entities.Projects;
using Studio.Domain.ValueObjects;
using System.Text;

namespace Studio.Application.Features.Projects.Commands.UpdateProject;

public class UpdateProjectCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateProjectCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(UpdateProjectCommand request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects
            .Include(x => x.Materials)
            .Include(x => x.Pictures)
            .Include(x => x.Videos)
            .Include(x => x.Locations)
            //.AsNoTracking()
            .Where(x => x.Id == request.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (project == null)
        {
            return Result<Guid>.Failed("پروژه ای با این شناسه یافت نشد");
        }

        var startDate = new PersianDate(request.StartDate);
        var endDate = new PersianDate(request.EndDate);

        project.Title = request.ProjectTitle;
        project.FamilyId = request.FamilyId;
        project.StartDate = startDate.Date;
        project.StartDateMiladi = startDate.MiladiDate.Value;
        project.EndDate = endDate.Date;
        project.EndDateMiladi = endDate.MiladiDate.Value;
        project.PicturesDirectory = request.PhotoBaseDir;
        project.VideosDirectory = request.VideoBaseDir;
        project.IsForce = request.IsForce;
        //project.StatusId = projectStatusId;
        project.DesginerId = request.DesignerId;
        project.EditorId = request.EditorId;
        project.ProjectTypeId = request.ProjectTypeId;

        //if (request.CheckList?.Any() ?? false)
        //{
        //    //var items = uow.Items.Where(x => itemsIds.Contains(x.Id)).ToList();
        //    project.CheckList = request.CheckList.Select(x => new ProjectCheckListItem
        //    {
        //        ItemId = x.ItemId,
        //        Priority = x.Priority,
        //        Title = x.Title,
        //        //IsDone = x.IsDone,
        //        //Description = x.des
        //    }).ToList();
        //}


        if (request.Materials?.Any() ?? false)
        {
            project.Materials = request.Materials.Select(x => new ProjectExpense
            {
                Description = x.Desc,
                Id = x.Id.HasValue ? x.Id.Value : Guid.Empty,
                ItemId = x.Material.Id,
                Title = x.Material.Title,
                Price = x.Expense
            }).ToList();
        }
        else
        {
            uow.ProjectExpenses.RemoveRange(project.Materials);
        }

        if (request.Locations?.Any() ?? false)
        {
            project.Locations = request.Locations.Select(x => new ProjectExpense
            {
                Description = x.Desc,
                Id = x.Id.HasValue ? x.Id.Value : Guid.Empty,
                ItemId = x.Location.Id,
                Title = x.Location.Title,
                Price = x.Expense
            }).ToList();
        }
        else
        {
            uow.ProjectExpenses.RemoveRange(project.Locations);
        }

        if (request.Photos?.Any() ?? false)
        {
            project.Pictures = request.Photos.Select(x => new ProjectFile
            {
                Description = x.Desc,
                Id = x.Id.HasValue ? x.Id.Value : Guid.Empty,
                Title = x.Code,
                WorkerId = x.Worker.Id
            }).ToList();
        }
        else
        {
            uow.ProjectFiles.RemoveRange(project.Pictures);
        }

        if (request.Videos?.Any() ?? false)
        {
            project.Videos = request.Videos.Select(x => new ProjectFile
            {
                Description = x.Desc,
                Id = x.Id.HasValue ? x.Id.Value : Guid.Empty,
                Title = x.Code,
                WorkerId = x.Worker.Id
            }).ToList();
        }
        else
        {
            uow.ProjectFiles.RemoveRange(project.Videos);
        }

        uow.Projects.Update(project);

        //if (request.ScheduleId.HasValue)
        //{
        //    var schedule = uow.Schedules.Where(x => x.Id == request.ScheduleId.Value).Single();
        //    schedule.ProjectId = project.Id;
        //    uow.Schedules.Update(schedule);
        //}
        LogUpdateProject(project);
        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
            return result.Failed<Guid>();

        return Result<Guid>.Ok(project.Id);
    }

    private void LogUpdateProject(Project project)
    {
        var oldProject = uow.Projects.AsNoTracking().Single(x => x.Id == project.Id);
        StringBuilder sb = new StringBuilder("ویرایش پروژه ");

        if (!oldProject.Title.Equals(project.Title))
        {
            sb.AppendLine($"تغییر عنوان از {oldProject.Title} به {project.Title}");
        }

        if (!oldProject.StartDate.Equals(project.StartDate))
        {
            sb.AppendLine($"تغییر تاریخ شروع از {oldProject.StartDate} به {project.StartDate}");
        }

        if (!oldProject.EndDate.Equals(project.EndDate))
        {
            sb.AppendLine($"تغییر تاریخ شروع از {oldProject.EndDate} به {project.EndDate}");
        }

        if (!oldProject.ProjectTypeId.Equals(project.ProjectTypeId))
        {
            sb.AppendLine($"تغییر نوع پروژه از {oldProject.ProjectType.Title} به {project.ProjectType.Title}");
        }

        if (!oldProject.IsForce.Equals(project.IsForce))
        {
            Func<bool, string> GetForceText = force => force ? "فوری" : "غیرفوری";
            sb.AppendLine($"تغییر وضعیت فوری پروژه از {GetForceText(oldProject.IsForce)} به {GetForceText(project.IsForce)}");
        }
        uow.ProjectLogs.Add(new ProjectLog
        {
            ProjectId = project.Id,
            ProjectStatusId = project.StatusId,
            DesignerStepId = project.DesignerStepId,
            EditorStepId = project.EditorStepId,
            Text = sb.ToString()
        });
    }
}

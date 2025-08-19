using Studio.Application.Common.Interfaces.Logging;
using Studio.Domain.Entities.Projects;
using Studio.Domain.ValueObjects;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace Studio.Application.Features.Projects.Commands.UpdateProject;

public class UpdateProjectCommandHandler(IStudioUnitOfWork uow, IProjectActivityLogger activityLogger) : IRequestHandler<UpdateProjectCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(UpdateProjectCommand request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects
            .Include(x => x.ProjectExpenses)
            .Include(x => x.ProjectFiles)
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

        foreach (var expense in project.ProjectExpenses.Where(x => x.ProjectExpenseType == Domain.Enums.ProjectExpenseTypes.Material))
        {
            project.ProjectExpenses.Remove(expense);
        }
        if (request.Materials?.Any() ?? false)
        {
            foreach (var expense in request.Materials)
            {
                project.ProjectExpenses.Add(new ProjectExpense
                {
                    Description = expense.Desc,
                    Id = expense.Id.HasValue ? expense.Id.Value : Guid.Empty,
                    ItemId = expense.Material.Id,
                    Title = expense.Material.Title,
                    Price = expense.Expense,
                    ProjectExpenseType = Domain.Enums.ProjectExpenseTypes.Material
                });
            }
        }

        foreach (var expense in project.ProjectExpenses.Where(x => x.ProjectExpenseType == Domain.Enums.ProjectExpenseTypes.Locations))
        {
            project.ProjectExpenses.Remove(expense);
        }
        if (request.Locations?.Any() ?? false)
        {
            foreach (var expense in request.Locations)
            {
                project.ProjectExpenses.Add(new ProjectExpense
                {
                    Description = expense.Desc,
                    Id = expense.Id.HasValue ? expense.Id.Value : Guid.Empty,
                    ItemId = expense.Location.Id,
                    Title = expense.Location.Title,
                    Price = expense.Expense,
                    ProjectExpenseType = Domain.Enums.ProjectExpenseTypes.Locations
                });
            }
        }

        foreach (var file in project.ProjectFiles.Where(x => x.ProjectFileType == Domain.Enums.ProjectFileTypes.Picture))
        {
            project.ProjectFiles.Remove(file);
        }
        if (request.Photos?.Any() ?? false)
        {
            foreach (var file in request.Photos)
            {
                project.ProjectFiles.Add(new ProjectFile
                {
                    Description = file.Desc,
                    Id = file.Id.HasValue ? file.Id.Value : Guid.Empty,
                    Title = file.Code,
                    WorkerId = file.Worker.Id,
                    ProjectFileType = Domain.Enums.ProjectFileTypes.Picture
                });
            }
        }


        foreach (var file in project.ProjectFiles.Where(x => x.ProjectFileType == Domain.Enums.ProjectFileTypes.Video))
        {
            project.ProjectFiles.Remove(file);
        }
        if (request.Videos?.Any() ?? false)
        {
            foreach (var file in request.Videos)
            {
                project.ProjectFiles.Add(new ProjectFile
                {
                    Description = file.Desc,
                    Id = file.Id.HasValue ? file.Id.Value : Guid.Empty,
                    Title = file.Code,
                    WorkerId = file.Worker.Id,
                    ProjectFileType = Domain.Enums.ProjectFileTypes.Video
                });
            }
        }


        uow.Projects.Update(project);

        //if (request.ScheduleId.HasValue)
        //{
        //    var schedule = uow.Schedules.Where(x => x.Id == request.ScheduleId.Value).Single();
        //    schedule.ProjectId = project.Id;
        //    uow.Schedules.Update(schedule);
        //}
        string log = LogUpdateProject(project);
        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!string.IsNullOrEmpty(log))
        {
            await activityLogger.LogAsync(project.Id, "ویرایش پروژه", log, result.Success);
        }
        if (!result.Success)
            return result.Failed<Guid>();

        return Result<Guid>.Ok(project.Id);
    }


    private string LogUpdateProject(Project project)
    {
        var oldProject = uow.Projects.AsNoTracking().Single(x => x.Id == project.Id);
        StringBuilder sb = new StringBuilder();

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
        return sb.ToString();
    }
}

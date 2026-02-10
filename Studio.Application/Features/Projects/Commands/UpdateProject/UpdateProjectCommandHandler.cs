using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Projects.Events;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;
using System.Text;

namespace Studio.Application.Features.Projects.Commands.UpdateProject;

public class UpdateProjectCommandHandler(
    IStudioUnitOfWork uow,
    IProjectActivityLogger activityLogger,
    ICurrentUserService currentUserService,
    IDomainEventDispatcher domainEventDispatcher
) : IRequestHandler<UpdateProjectCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateProjectCommand request, CancellationToken ct)
    {
        var project = await uow.Projects
            .Include(x => x.ProjectType)
            .Include(x => x.ProjectExpenses)
            .Include(x => x.ProjectFiles)
            .Where(x => x.Id == request.Id)
            .SingleOrDefaultAsync(ct);

        if (project == null)
        {
            return Result<long>.Failed("پروژه ای با این شناسه یافت نشد");
        }

        #region CheckPermission

        if (currentUserService.Role != Domain.Enums.Roles.Admin)
        {
            var userRoleId = currentUserService.UserRoleId;
            var projectTypesHasAccess = await uow.DataPermissions
                .AsNoTracking()
                .Where(x => x.UserRoleId == userRoleId && x.Category == DataPermissionCategories.ProjectType)
                .Select(x => new { x.RowId, x.CanView, x.DiscountPercent })
                .ToListAsync(ct);

            var projectTypeAccess = projectTypesHasAccess
                .Where(x => x.RowId == project.ProjectTypeId)
                .Single();

            if (!projectTypeAccess.CanView)
            {
                return Result<long>.Failed("شما مجوز ویرایش این نوع پروژه را ندارید!");
            }

            projectTypeAccess = projectTypesHasAccess
                .Where(x => x.RowId == request.ProjectTypeId)
                .Single();

            if (!projectTypeAccess.CanView)
            {
                return Result<long>.Failed("شما مجوز ویرایش به این نوع پروژه را ندارید!");
            }

            var newProjectTypeMaxDiscountPercent = projectTypeAccess.DiscountPercent ?? 0;

            if (await uow.Invoices
                    .Where(x => x.ProjectId == request.Id)
                    .AnyAsync(x => x.DiscountPercent > newProjectTypeMaxDiscountPercent, ct))
            {
                StringBuilder sb = new StringBuilder()
                    .Append("برای این پروژه فاکتوری با بیش از ")
                    .Append(newProjectTypeMaxDiscountPercent)
                    .Append(" %")
                    .Append("تخفیف ثبت شده و به همین علت اجازه تغییر به این نوع پروژه را ندارید");

                return Result<long>.Failed(sb.ToString());
            }
        }

        #endregion

        var startDate = new PersianDate(request.StartDate);
        var endDate = new PersianDate(request.EndDate);

        project.SubmitStatus = ProjectSubmitStatus.Submitted;
        project.Title = request.ProjectTitle;
        project.FamilyId = request.FamilyId;
        bool isStartDateChanged = project.StartDate != startDate.Date;
        project.StartDate = startDate.Date;
        project.StartDateMiladi = startDate.MiladiDate.Value;
        project.EndDate = endDate.Date;
        project.EndDateMiladi = endDate.MiladiDate;
        project.PicturesDirectory = request.PhotoBaseDir;
        project.VideosDirectory = request.VideoBaseDir;
        project.IsForce = request.IsForce;
        //project.StatusId = projectStatusId;
        project.DesignerId = request.DesignerId;
        project.EditorId = request.EditorId;
        project.ProjectTypeId = request.ProjectTypeId;
        project.HasContract = request.HasContract;
        project.ContractFileUrl = request.ContractUrl;
        project.ContractDate = request.ContractDate.ToEnglishNumber();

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

        foreach (var expense in
                 project.ProjectExpenses.Where(x => x.ProjectExpenseType == ProjectExpenseTypes.Material))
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
                    Id = expense.Id ?? 0,
                    ItemId = expense.Material.Id,
                    Title = expense.Material.Title,
                    Price = expense.Expense,
                    ProjectExpenseType = ProjectExpenseTypes.Material
                });
            }
        }

        var oldLocations = project.ProjectExpenses.Where(x => x.ProjectExpenseType == ProjectExpenseTypes.Location);
        foreach (var oldLocation in oldLocations)
        {
            project.ProjectExpenses.Remove(oldLocation);
        }

        if (request.Locations?.Any() ?? false)
        {
            foreach (var expense in request.Locations)
            {
                project.ProjectExpenses.Add(new ProjectExpense
                {
                    Description = expense.Desc,
                    Id = expense.Id ?? 0,
                    ItemId = expense.Location.Id,
                    Title = expense.Location.Title,
                    Price = expense.Expense,
                    ProjectExpenseType = ProjectExpenseTypes.Location
                });
            }
        }

        var oldBeneficiaries = project.ProjectExpenses.Where(x => x.ProjectExpenseType == ProjectExpenseTypes.Beneficiary);
        foreach (var oldBeneficiary in oldBeneficiaries)
        {
            project.ProjectExpenses.Remove(oldBeneficiary);
        }

        if (request.Beneficiaries?.Any() ?? false)
        {
            foreach (var expense in request.Beneficiaries)
            {
                project.ProjectExpenses.Add(new ProjectExpense
                {
                    Description = expense.Desc,
                    Id = expense.Id ?? 0,
                    ItemId = expense.Beneficiary.Id,
                    Title = expense.Beneficiary.Title,
                    Price = expense.Expense,
                    ProjectExpenseType = ProjectExpenseTypes.Beneficiary
                });
            }
        }

        foreach (var file in project.ProjectFiles.Where(x => x.ProjectFileType == ProjectFileTypes.Picture))
        {
            project.ProjectFiles.Remove(file);
        }

        if (request.Photos?.Any() ?? false)
        {
            //if (request.Photos.Any(x => x.NeedUpload))
            //    project.SubmitStatus = ProjectSubmitStatus.Draft;

            foreach (var file in request.Photos.Where(x => !x.NeedUpload))
            {
                project.ProjectFiles.Add(new ProjectFile
                {
                    Description = file.Desc,
                    Id = file.Id ?? 0,
                    Title = file.Code,
                    WorkerId = file.Worker?.Id,
                    ProjectFileType = ProjectFileTypes.Picture,
                    FileId = file.FileId
                });
            }
        }


        foreach (var file in project.ProjectFiles.Where(x => x.ProjectFileType == ProjectFileTypes.Video))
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
                    Id = file.Id ?? 0,
                    Title = file.Code,
                    WorkerId = file.Worker?.Id,
                    ProjectFileType = ProjectFileTypes.Video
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
        string logMsg = LogUpdateProject(project);
        var result = await uow.SaveChangesAsync(ct);
        if (!string.IsNullOrEmpty(logMsg))
        {
            await activityLogger.LogAsync(project.Id, logMsg, LogTypes.EditProject, result.Success);
        }

        project.AddDomainEvent(new CreateOrUpdateProjectEvent
        {
            IsCreate = false,
            ProjectId = project.Id,
            StartDate = project.StartDate,
            IsStartDateChanged = isStartDateChanged,
            HasNewBeneficiaries = oldBeneficiaries.Any() == false && (request.Beneficiaries?.Any() ?? false) == true
        });

        if (!result.Success)
        {
            project.ClearDomainEvents();
            return result.Failed<long>();
        }

        await domainEventDispatcher.DispatchEventsAsync(project.DomainEvents, ct);
        project.ClearDomainEvents();

        return Result<long>.Ok(project.Id);
    }


    private string LogUpdateProject(Project project)
    {
        var oldProject = uow.Projects
            .AsNoTracking()
            .Include(x => x.ProjectType)
            .Where(x => x.Id == project.Id)
            .Single();
        StringBuilder sb = new StringBuilder();

        if (!oldProject.Title.Equals(project.Title))
        {
            sb.AppendLine($"تغییر عنوان از {oldProject.Title} به {project.Title}");
        }

        if (!oldProject.StartDate.Equals(project.StartDate))
        {
            sb.AppendLine($"تغییر تاریخ شروع از {oldProject.StartDate} به {project.StartDate}");
        }

        if (!string.Equals(oldProject.EndDate ?? string.Empty,
                project.EndDate ?? string.Empty,
                StringComparison.Ordinal))

        {
            sb.AppendLine($"تغییر تاریخ پایان از {oldProject.EndDate ?? ""} به {project.EndDate ?? ""}");
        }

        if (!oldProject.ProjectTypeId.Equals(project.ProjectTypeId))
        {
            var newProjectType = uow.Items
                .Where(x => x.Id == project.ProjectTypeId)
                .Select(x => x.Title)
                .Single();
            sb.AppendLine($"تغییر نوع پروژه از {oldProject.ProjectType.Title} به {newProjectType}");
        }

        if (!oldProject.IsForce.Equals(project.IsForce))
        {
            string GetText(bool force) => force ? "فوری" : "غیرفوری";
            sb.AppendLine($"تغییر وضعیت فوری پروژه از {GetText(oldProject.IsForce)} به {GetText(project.IsForce)}");
        }

        if (!oldProject.HasContract.Equals(project.HasContract))
        {
            string GetText(bool hasContract) => hasContract ? "با قرارداد" : "بدون قراردارد";
            sb.AppendLine(
                $"تغییر وضعیت قرارداد پروژه از {GetText(oldProject.HasContract)} به {GetText(project.HasContract)}");
        }

        var oldContractDate = oldProject.ContractDate ?? string.Empty;
        var contractDate = project.ContractDate ?? string.Empty;

        if (!oldContractDate.Equals(contractDate))
        {
            sb.AppendLine($"تغییر تاریخ قرارداد از {oldContractDate} به {contractDate}");
        }

        return sb.ToString();
    }
}
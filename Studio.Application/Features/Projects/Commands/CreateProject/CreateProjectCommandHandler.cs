using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommandHandler(
    IStudioUnitOfWork uow, 
    IProjectActivityLogger activityLogger,
    ICurrentUserService currentUserService
    ) : IRequestHandler<CreateProjectCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateProjectCommand request, CancellationToken ct)
    {
        // 1) پیش‌نیاز: داشتن حداقل یک وضعیت پروژه
        var projectStatusId = await uow.ProjectStatuses
            .OrderBy(x => x.Priority)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(ct);

        if (projectStatusId == 0)
        {
            // توجه: در این نقطه پروژه‌ای وجود ندارد که به آن FK بدهیم.
            // اگر می‌خواهی این تلاش ناموفق هم لاگ شود، بهتر است یک جدول Activity عمومی بسازی یا ProjectId را nullable کنی.
            return Result<long>.Failed("لطفاً ابتدا وضعیت های پروژه را تعریف کنید!");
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
                .Where(x => x.RowId == request.ProjectTypeId)
                .Single();

            if (!projectTypeAccess.CanView)
            {
                return Result<long>.Failed("شما مجوز ایجاد این نوع پروژه را ندارید!");
            }
        }
        #endregion

        // 2) ساخت پروژه
        var startDate = new PersianDate(request.StartDate);
        var endDate = new PersianDate(request.EndDate);
        var project = new Project
        {
            Id = 0,
            Title = request.ProjectTitle,
            FamilyId = request.FamilyId,
            StartDate = startDate.Date,
            StartDateMiladi = startDate.MiladiDate.Value,
            EndDate = endDate.Date,
            EndDateMiladi = endDate.MiladiDate,
            PicturesDirectory = request.PhotoBaseDir,
            VideosDirectory = request.VideoBaseDir,
            IsForce = request.IsForce,
            StatusId = projectStatusId,
            DesignerId = request.DesignerId,
            EditorId = request.EditorId,
            ProjectTypeId = request.ProjectTypeId,
            HasContract = request.HasContract,
            ContractFileUrl = request.ContractUrl,
            ContractDate = request.ContractDate.ToEnglishNumber(),
            SubmitStatus = ProjectSubmitStatus.Submitted
        };
        project.ProjectExpenses = new List<ProjectExpense>();
        project.ProjectFiles = new List<ProjectFile>();

        if (request.CheckList?.Any() ?? false)
        {
            project.CheckLists = request.CheckList.Select(x => new ProjectCheckListItem
            {
                ParentId = project.Id,
                ItemId = x.ItemId,
                Priority = x.Priority,
                Title = x.Title,
            }).ToList();
        }

        if (request.Materials?.Any() ?? false)
        {
            request.Materials.ForEach(x => project.ProjectExpenses.Add(new ProjectExpense
            {
                Description = x.Desc,
                Id = x.Id ?? 0,
                ItemId = x.Material.Id,
                Title = x.Material.Title,
                Price = x.Expense,
                ProjectExpenseType = Domain.Enums.ProjectExpenseTypes.Material
            }));
        }

        if (request.Locations?.Any() ?? false)
        {
            request.Locations.ForEach(x => project.ProjectExpenses.Add(new ProjectExpense
            {
                Description = x.Desc,
                Id = x.Id ?? 0,
                ItemId = x.Location.Id,
                Title = x.Location.Title,
                Price = x.Expense,
                ProjectExpenseType = Domain.Enums.ProjectExpenseTypes.Location
            }));
        }

        if (request.Beneficiaries?.Any() ?? false)
        {
            request.Beneficiaries.ForEach(x => project.ProjectExpenses.Add(new ProjectExpense
            {
                Description = x.Desc,
                Id = x.Id ?? 0,
                ItemId = x.Beneficiary.Id,
                Title = x.Beneficiary.Title,
                Price = x.Expense,
                ProjectExpenseType = Domain.Enums.ProjectExpenseTypes.Beneficiary
            }));
        }

        if (request.Photos?.Any() ?? false)
        {
            if (request.Photos.Any(x => x.NeedUpload))
                project.SubmitStatus = Domain.Enums.ProjectSubmitStatus.Draft;

            foreach (var photo in request.Photos.Where(x => !x.NeedUpload))
            {
                project.ProjectFiles.Add(new ProjectFile
                {
                    Description = photo.Desc,
                    Id = photo.Id ?? 0,
                    Title = photo.Code,
                    WorkerId = photo.Worker.Id,
                    ProjectFileType = Domain.Enums.ProjectFileTypes.Picture
                });
            }
        }

        if (request.Videos?.Any() ?? false)
        {
            request.Videos.ForEach(x => project.ProjectFiles.Add(new ProjectFile
            {
                Description = x.Desc,
                Id = x.Id ?? 0,
                Title = x.Code,
                WorkerId = x.Worker.Id,
                ProjectFileType = Domain.Enums.ProjectFileTypes.Video
            }));
        }

        uow.Projects.Add(project);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
        {
            // Best-effort: تلاش برای ثبت لاگ شکست (ممکن است اگر مشکل دیتا/کانکشن باشد، این هم شکست بخورد)
            try
            {
                await activityLogger.LogAsync(
                    project.Id,
                    "ایجاد پروژه",
                    $"ایجاد پروژه ناموفق بود: {saveResult.Message}",
                    false,
                    ct
                );
            }
            catch { /* swallow: نمی‌گذاریم خطای لاگ مسیر را تغییر دهد */ }

            return saveResult.Failed<long>();
        }

        if (request.ScheduleId.HasValue)
        {
            var schedule = uow.Schedules.Where(x => x.Id == request.ScheduleId.Value).Single();
            schedule.ProjectId = project.Id;
            uow.Schedules.Update(schedule);
        }

        saveResult = await uow.SaveChangesAsync(ct);

        if (!saveResult.Success)
        {
            // Best-effort: تلاش برای ثبت لاگ شکست (ممکن است اگر مشکل دیتا/کانکشن باشد، این هم شکست بخورد)
            try
            {
                await activityLogger.LogAsync(
                    project.Id,
                    "ایجاد پروژه",
                    $"ایجاد پروژه ناموفق بود: {saveResult.Message}",
                    false,
                    ct
                );
            }
            catch { /* swallow: نمی‌گذاریم خطای لاگ مسیر را تغییر دهد */ }

            return saveResult.Failed<long>();
        }


        // 7) لاگ موفقیت
        await activityLogger.LogAsync(
            project.Id,
            "ایجاد پروژه",
            $"ایجاد پروژه {project.Title}",
            true,
            ct
        );

        return Result<long>.Ok(project.Id);
    }
}
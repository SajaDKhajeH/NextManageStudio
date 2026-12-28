using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Products.Queries.GetSetting;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Notifications;
using Studio.Domain.Common;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;
using System.Text;

namespace Studio.Application.Features.Projects.Commands.UpdateProject;

public class UpdateProjectCommandHandler(
    IStudioUnitOfWork uow,
    ISender mediator,
    ICurrentUserService currentUserService,
    IDomainEventDispatcher domainEventDispatcher,
    IProjectAccessService projectAccess,
    IProjectNotifications projectNotifications
) : IRequestHandler<UpdateProjectCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateProjectCommand request, CancellationToken ct)
    {

        var project = await uow.Projects
            .Include(x => x.ProjectProjectTypes)
            .Include(x => x.ProjectTimes).ThenInclude(x => x.Photos)
            .Include(x => x.ProjectTimes).ThenInclude(x => x.Videos)
            .Include(x => x.ProjectTimes).ThenInclude(x => x.Staffs)
            .Include(x => x.ProjectTimes).ThenInclude(x => x.Equipments)
            .Include(x => x.ProjectTimes).ThenInclude(x => x.Albums)
            .Include(x => x.ProjectTags).ThenInclude(x => x.Tag)
            .Where(x => x.Id == request.Id)
            .SingleOrDefaultAsync(ct);


        if (project == null)
        {
            return Result<long>.Failed("پروژه ای با این شناسه یافت نشد");
        }
        var teamBefore = ProjectTeamSnapshot.Capture(project);

        var duplicateCode = await uow.Projects
            .Where(x => x.Code == request.ProjectCode && x.Id != request.Id)
            .AnyAsync(ct);

        if (duplicateCode)
        {
            return Result<long>.Failed("کد پروژه تکراری است. لطفاً کد دیگری انتخاب کنید.");
        }

        var duplicateTimes = request.ProjectTimes
           .GroupBy(x => new
           {
               x.Date,
               x.Time,
               LocationId = x.Location?.Id,
               HallId = x.Hall?.Id
           })
           .Where(g => g.Count() > 1)
           .Select(g => g.First())
           .ToList();

        if (duplicateTimes.Any())
        {
            var pt = duplicateTimes.First();
            return Result<long>.Failed(
                $"تایم تکراری ثبت کردید.{pt.Date}-{pt.Time}-{pt.Location?.Title}-{pt.Hall?.Title}");
        }


        #region CheckPermission

        // SEC-P04: the project's current types AND the requested ones — moving a project away from a type is a use
        // of that type, so a user denied the current type cannot "switch it" to an allowed one.
        var currentProjectTypeIds = await uow.ProjectProjectTypes
            .Where(x => x.ProjectId == request.Id)
            .Select(x => x.ProjectTypeId)
            .ToListAsync(ct);
        var access = await projectAccess.CanUseProjectTypesAsync(currentProjectTypeIds.Concat(request.ProjectTypeIds ?? []), ct);
        if (!access.Success)
            return access.Failed<long>();

        if (currentUserService.Role != Domain.Enums.Roles.Admin)
        {
            // Existing invoices must stay within the discount allowance of the new types.
            var userRoleId = currentUserService.UserRoleId;
            var newProjectTypeMaxDiscountPercent = (await uow.DataPermissions
                .AsNoTracking()
                .Where(x => x.UserRoleId == userRoleId && x.Category == DataPermissionCategories.ProjectType)
                .Where(x => (request.ProjectTypeIds ?? new List<long>()).Contains(x.RowId))
                .Select(x => x.DiscountPercent)
                .ToListAsync(ct))
                .Max() ?? 0;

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

        project.FamilyId = request.FamilyId;
        project.Code = request.ProjectCode;
        project.IsForce = request.IsForce;
        project.Description = request.Description;


        #region ProjectTypes
        foreach (var oldType in project.ProjectProjectTypes.ToList())
        {
            if (!request.ProjectTypeIds.Contains(oldType.ProjectTypeId))
                project.ProjectProjectTypes.Remove(oldType);
        }
        foreach (var typeId in request.ProjectTypeIds)
        {
            if (!project.ProjectProjectTypes.Any(x => x.ProjectTypeId == typeId))
                project.ProjectProjectTypes.Add(new ProjectProjectType { ProjectId = project.Id, ProjectTypeId = typeId });
        }
        #endregion

        #region ProjectTimes
        var lockEnabled = false;
        var executionTimes = new List<ExecutionTimeInput>();
        var hadLinkedTimes = project.ProjectTimes.Any(x => x.ScheduleId != null);
        if (request.ProjectTimes?.Any() ?? false)
        {
            var isToman = (await mediator.Send(new GetSettingQuery(SettingKeys.IsToman), ct)) == "1";
            var teamUserIds = ProjectTimeBuilder.CollectTeamUserIds(request.ProjectTimes);
            var teamUserRoles = teamUserIds.Length == 0
                ? new List<UserRole>()
                : await uow.UserRoles.Where(x => teamUserIds.Contains(x.UserId)).ToListAsync(ct);

            var newTimes = ProjectTimeBuilder.Build(
                project.Id,
                project.TenantId,
                request.ProjectTimes,
                teamUserRoles,
                isToman);

            var shownUserRoleIds = await ProjectTeamRetention.ShownUserRoleIdsAsync(uow, project.ProjectTimes, ct);
            foreach (var (model, newTime) in request.ProjectTimes.Zip(newTimes))
                if (newTime.Id != 0 && project.ProjectTimes.FirstOrDefault(x => x.Id == newTime.Id) is { } stored)
                    ProjectTeamRetention.KeepUnsent(stored, newTime, model.RemovedTeamIds, shownUserRoleIds);

            // Lock rule: checked against the persisted values before anything tracked is changed.
            lockEnabled = await ScheduleLinkedTimeLock.IsEnabledAsync(uow, project.TenantId, ct);
            if (lockEnabled)
            {
                var active = await ScheduleLinkedTimeLock.ActiveScheduleIdsAsync(uow, project.ProjectTimes, ct);
                var lockCheck = ScheduleLinkedTimeLock.CheckUpdate(project.ProjectTimes, newTimes, active);
                if (!lockCheck.Success)
                    return lockCheck.Failed<long>();
            }

            var removedIds = project.ProjectTimes.Where(o => newTimes.All(n => n.Id != o.Id)).Select(x => x.Id).ToList();
            if (await ExecutionAssignments.HasActivityAsync(uow, removedIds, ct))
                return Result<long>.Invalid(ExecutionAssignments.RemovedTimeMessage);

            // APP-100: removing while enumerating the tracked collection threw "Collection was modified".
            ProjectTimeSync.RemoveMissing(project.ProjectTimes, newTimes);
            foreach (var newTime in newTimes)
            {
                if (newTime.Id == 0)
                {
                    project.ProjectTimes.Add(newTime);
                }
                else
                {
                    var oldTime = project.ProjectTimes.FirstOrDefault(x => x.Id == newTime.Id);
                    if (oldTime == null)
                        return Result<long>.Invalid("زمان پروژه ارسال شده متعلق به این پروژه نیست");

                    if (!newTime.Equals(oldTime))
                    {
                        uow.ChangeValues(oldTime, newTime);

                        SyncCollection(oldTime.Equipments, newTime.Equipments,
                            (o, n) => uow.ChangeValues(o, n));

                        SyncCollection(oldTime.Staffs, newTime.Staffs,
                            (o, n) => uow.ChangeValues(o, n));

                        SyncCollection(oldTime.Photos, newTime.Photos,
                            (o, n) => uow.ChangeValues(o, n));

                        SyncCollection(oldTime.Videos, newTime.Videos,
                            (o, n) => uow.ChangeValues(o, n));

                        SyncCollection(oldTime.Albums, newTime.Albums,
                            (o, n) => uow.ChangeValues(o, n));
                    }
                }
            }

            // Request order = build order; new times receive their ids in the save below.
            executionTimes = request.ProjectTimes
                .Zip(newTimes, (model, time) => new ExecutionTimeInput(model.ExecutionAssignments, time)).ToList();
        }
        #endregion


        // The project and its staff SMS queue rows commit together (new times need their ids before staging).
        var result = await uow.ExecuteInTransactionAsync(async txCt =>
        {
            // A save that was validated while the lock was off must not slip past a lock switched on in between.
            await uow.AcquireExclusiveLockAsync(ScheduleLinkedTimeLock.SettingLockName(project.TenantId), txCt);
            if (!lockEnabled && await ScheduleLinkedTimeLock.IsEnabledAsync(uow, project.TenantId, txCt)
                && (request.ProjectTimes?.Any() ?? false) && hadLinkedTimes)
                return Result.Conflict(ScheduleLinkedTimeLock.SettingChangedMessage);

            var saved = await uow.SaveChangesAsync(txCt);
            if (!saved.Success)
                return saved;
            var assigned = await ExecutionAssignments.ApplyAsync(uow, project.TenantId, currentUserService.Role,
                request.ProjectTypeIds ?? [], executionTimes, txCt);
            if (!assigned.Success)
                return assigned;
            await projectNotifications.StageAsync(project, teamBefore, txCt);
            return await uow.SaveChangesAsync(txCt);
        }, ct);

        if (!result.Success)
        {
            project.ClearDomainEvents();
            return result.Failed<long>();
        }

        await domainEventDispatcher.DispatchEventsAsync(project.DomainEvents, ct);
        project.ClearDomainEvents();

        return Result<long>.Ok(project.Id);
    }

    private static void SyncCollection<T>(
    ICollection<T> oldItems,
    ICollection<T> newItems,
    Action<T, T> updateExisting)
    where T : BaseEntity
    {
        // حذف آیتم‌هایی که در لیست جدید نیستند
        var newIds = newItems.Select(x => x.Id).ToHashSet();
        var toRemove = oldItems.Where(x => x.Id != 0 && !newIds.Contains(x.Id)).ToList();
        foreach (var item in toRemove)
            oldItems.Remove(item);

        // افزودن جدید یا آپدیت موجود
        foreach (var newItem in newItems)
        {
            if (newItem.Id == 0)
            {
                oldItems.Add(newItem);
            }
            else
            {
                var oldItem = oldItems.Single(x => x.Id == newItem.Id);
                updateExisting(oldItem, newItem);
            }
        }
    }


    /*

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

        var oldDesc = oldProject.Description ?? "";
        var projectDesc = project.Description ?? "";

        if (!oldDesc.Equals(projectDesc))
        {
            sb.AppendLine($"تغییر توضیحات از {oldDesc} به {projectDesc}");
        }

        //if (!oldProject.StartDate.Equals(project.StartDate))
        //{
        //    sb.AppendLine($"تغییر تاریخ شروع از {oldProject.StartDate} به {project.StartDate}");
        //}

        //if (!string.Equals(oldProject.EndDate ?? string.Empty,
        //        project.EndDate ?? string.Empty,
        //        StringComparison.Ordinal))

        //{
        //    sb.AppendLine($"تغییر تاریخ پایان از {oldProject.EndDate ?? ""} به {project.EndDate ?? ""}");
        //}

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

        var oldContractNumber = oldProject.ContractNumber ?? string.Empty;
        var contractNumber = project.ContractNumber ?? string.Empty;

        if (!oldContractNumber.Equals(contractNumber))
        {
            sb.AppendLine($"تغییر شماره قرارداد از {oldContractNumber} به {contractNumber}");
        }

        if (oldProject.Code != project.Code)
        {
            sb.AppendLine($"تغییر کد پروژه از {oldProject.Code} به {project.Code}");
        }

        return sb.ToString();
    }

    /// <summary>
    /// Reconciles a ProjectTime's Expenses/Files with the incoming model: updates existing rows
    /// in place, inserts new ones, and removes (soft-deletes via interceptor) the ones no longer
    /// present. Works against tracked entities only, so no duplicate tracking can occur.
    /// </summary>
    private static void MergeProjectTimeChildren(
        ProjectTime target,
        Shared.ProjectTimeModel model,
        IReadOnlyCollection<Domain.Entities.UserRole> teamUserRoles)
    {
        target.Expenses ??= new List<ProjectExpense>();
        target.Files ??= new List<ProjectFile>();

        // ---- Expenses: materials + team (beneficiaries) ----
        var incomingExpenses = new List<(long Id, long ItemId, string Title, string SubTitle, string Desc, decimal Price, ProjectExpenseTypes Type)>();

        if (model.Materials != null)
        {
            foreach (var m in model.Materials)
            {
                incomingExpenses.Add((m.Id ?? 0, m.Material.Id, m.Material.Title, "", m.Desc, m.Expense, ProjectExpenseTypes.Material));
            }
        }

        if (model.Team != null)
        {
            foreach (var b in model.Team)
            {
                if (teamUserRoles.Any(y => y.UserId == b.Beneficiary.Id && y.RoleId == b.Role.Id))
                {
                    var userRoleId = teamUserRoles.Single(y => y.UserId == b.Beneficiary.Id && y.RoleId == b.Role.Id).Id;
                    incomingExpenses.Add((b.Id ?? 0, userRoleId, b.Beneficiary.Title, b.Role.Title, b.Desc, b.Expense, ProjectExpenseTypes.Beneficiary));
                }
            }
        }

        MergeChildren(
            target.Expenses,
            incomingExpenses,
            entityKey: e => e.Id,
            modelKey: m => m.Id,
            onExisting: (e, m) =>
            {
                e.ItemId = m.ItemId;
                e.Title = m.Title;
                e.SubTitle = m.SubTitle;
                e.Description = m.Desc;
                e.Price = m.Price;
                e.ProjectExpenseType = m.Type;
            },
            create: m => new ProjectExpense
            {
                Id = 0,
                ItemId = m.ItemId,
                Title = m.Title,
                SubTitle = m.SubTitle,
                Description = m.Desc,
                Price = m.Price,
                ProjectExpenseType = m.Type,
                ProjectId = target.ProjectId
            });

        // ---- Files: photos + videos + documents ----
        var incomingFiles = new List<(long Id, string Code, string Desc, long? WorkerId, long? FileId, long? ScheduleId, long? ClipTypeId, ProjectFileTypes Type)>();

        if (model.Photos != null)
        {
            foreach (var f in model.Photos.Where(x => !x.NeedUpload))
            {
                incomingFiles.Add((f.Id ?? 0, f.Code, f.Desc,
                    (f.Worker?.Id ?? 0) <= 0 ? null : f.Worker.Id,
                    f.FileId,
                    (f.Schedule?.Id ?? 0) <= 0 ? null : f.Schedule.Id,
                    null,
                    ProjectFileTypes.Picture));
            }
        }

        if (model.Videos != null)
        {
            foreach (var f in model.Videos)
            {
                incomingFiles.Add((f.Id ?? 0, f.Code, f.Desc,
                    (f.Worker?.Id ?? 0) <= 0 ? null : f.Worker.Id,
                    f.FileId,
                    null,
                    (f.ClipType?.Id ?? 0) <= 0 ? null : f.ClipType.Id,
                    ProjectFileTypes.Video));
            }
        }

        if (model.Documents != null)
        {
            foreach (var f in model.Documents)
            {
                incomingFiles.Add((f.Id ?? 0, f.Code, f.Desc,
                    (f.Worker?.Id ?? 0) <= 0 ? null : f.Worker.Id,
                    f.FileId,
                    null,
                    null,
                    ProjectFileTypes.Document));
            }
        }

        MergeChildren(
            target.Files,
            incomingFiles,
            entityKey: f => f.Id,
            modelKey: m => m.Id,
            onExisting: (f, m) =>
            {
                f.Title = m.Code;
                f.Description = m.Desc;
                f.WorkerId = m.WorkerId;
                f.FileId = m.FileId;
                f.ScheduleId = m.ScheduleId;
                f.ClipTypeId = m.ClipTypeId;
                f.ProjectFileType = m.Type;
            },
            create: m => new ProjectFile
            {
                Id = 0,
                Title = m.Code,
                Description = m.Desc,
                WorkerId = m.WorkerId,
                FileId = m.FileId,
                ScheduleId = m.ScheduleId,
                ClipTypeId = m.ClipTypeId,
                ProjectFileType = m.Type
            });
    }

    /// <summary>
    /// Generic in-place merge for a tracked child collection: keep/update rows whose key is in
    /// <paramref name="incoming"/>, insert new rows, and remove the rest (soft-delete via interceptor).
    /// </summary>
    private static void MergeChildren<TEntity, TModel>(
        ICollection<TEntity> existing,
        List<TModel> incoming,
        Func<TEntity, long> entityKey,
        Func<TModel, long> modelKey,
        Action<TEntity, TModel> onExisting,
        Func<TModel, TEntity> create)
        where TEntity : CreateableEntity
    {
        var keepIds = incoming.Where(m => modelKey(m) > 0).Select(modelKey).ToHashSet();

        foreach (var old in existing.Where(e => !keepIds.Contains(entityKey(e))).ToList())
        {
            existing.Remove(old);
        }

        foreach (var m in incoming)
        {
            var id = modelKey(m);
            if (id > 0)
            {
                var ent = existing.Single(e => entityKey(e) == id);
                onExisting(ent, m);
            }
            else
            {
                existing.Add(create(m));
            }
        }
    }*/
}

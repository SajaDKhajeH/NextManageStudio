using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Products.Queries.GetSetting;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.Tags;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommandHandler(
    IStudioUnitOfWork uow,
    ISender mediator,
    IDomainEventDispatcher domainEventDispatcher,
    ICurrentTenantService currentTenantService,
    IProjectAccessService projectAccess,
    IProjectNotifications projectNotifications,
    ICurrentUserService currentUser
) : IRequestHandler<CreateProjectCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateProjectCommand request, CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;

        var duplicateCode = await uow.Projects
            .Where(x => x.Code != null && x.Code == request.ProjectCode)
            .Where(x => x.TenantId == tenantId)
            .SingleOrDefaultAsync(ct);

        if (duplicateCode != null)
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


        var projectStatusId = await uow.ProjectStatuses
            .OrderBy(x => x.Priority)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(ct);

        if (projectStatusId == 0)
        {
            return Result<long>.Failed("لطفاً ابتدا وضعیت های پروژه را تعریف کنید!");
        }

        // SEC-P04: shared project-type access rule.
        var access = await projectAccess.CanUseProjectTypesAsync(request.ProjectTypeIds ?? [], ct);
        if (!access.Success)
            return access.Failed<long>();

        var project = new Project
        {
            Id = 0,
            Code = request.ProjectCode,
            Description = request.Description,
            FamilyId = request.FamilyId,
            IsForce = request.IsForce,
            StatusId = projectStatusId,
            ProjectTags = new List<ProjectTag>(),
            ProjectProjectTypes = new List<ProjectProjectType>(),
            ProjectTimes = new List<ProjectTime>()
        };

        var projectTypeIds = request.ProjectTypeIds ?? new List<long>();
        foreach (var typeId in projectTypeIds)
        {
            project.ProjectProjectTypes.Add(new ProjectProjectType { ProjectTypeId = typeId });
        }

        if (request.ProjectTimes?.Any() ?? false)
        {
            var isToman = (await mediator.Send(new GetSettingQuery(SettingKeys.IsToman), ct)) == "1";
            var teamUserIds = ProjectTimeBuilder.CollectTeamUserIds(request.ProjectTimes);
            var teamUserRoles = teamUserIds.Length == 0
                ? new List<UserRole>()
                : await uow.UserRoles.Where(x => teamUserIds.Contains(x.UserId)).ToListAsync(ct);
            project.ProjectTimes = ProjectTimeBuilder.Build(
                projectId: 0, // new project: EF fixes ProjectId up through the ProjectTimes navigation on save
                tenantId: currentTenantService.CurrentTenant.TenantId,
                request.ProjectTimes,
                teamUserRoles,
                isToman);
        }


        // CRIT-07 / MAJ-07: project + schedule/deposit linkage are committed together or not at all.
        // Request order = build order: pairs each sent time with the entity that will receive its id.
        var executionTimes = (request.ProjectTimes ?? []).Zip(project.ProjectTimes,
            (model, time) => new ExecutionTimeInput(model.ExecutionAssignments, time)).ToList();
        var persisted = await uow.ExecuteInTransactionAsync(txCt => PersistAsync(project, request.ScheduleId, executionTimes, txCt), ct);
        if (!persisted.Success)
        {
            project.ClearDomainEvents();
            return persisted;
        }

        // MAJ-02: events only after a successful commit (staff SMS queue rows were staged inside the transaction).
        await domainEventDispatcher.DispatchEventsAsync(project.DomainEvents, ct);
        project.ClearDomainEvents();

        return Result<long>.Ok(project.Id);
    }

    private async Task<Result<long>> PersistAsync(Project project, long? scheduleId, List<ExecutionTimeInput> executionTimes,
        CancellationToken ct)
    {
        if (scheduleId.HasValue)
        {
            // APP-104: linking a schedule is check-then-act; serialize it with the day batch (same lock name) and
            // validate the schedule before anything is written.
            var target = await uow.Schedules.AsNoTracking()
                .Where(x => x.Id == scheduleId.Value)
                .Select(x => new { x.TenantId, x.Date })
                .SingleOrDefaultAsync(ct);
            if (target is null)
                return Result<long>.NotFound("نوبت انتخاب‌شده یافت نشد!");

            await uow.AcquireExclusiveLockAsync(ScheduleProjectLock.For(target.TenantId, target.Date), ct);

            var state = await uow.Schedules.AsNoTracking()
                .Where(x => x.Id == scheduleId.Value)
                .Select(x => new { x.ProjectId, x.IsCanceled, x.FamilyId })
                .SingleAsync(ct);
            if (state.ProjectId != null)
                return Result<long>.Conflict("برای این نوبت قبلاً پروژه ثبت شده است");
            if (state.IsCanceled)
                return Result<long>.Invalid("نوبت انتخاب‌شده لغو شده است");
            if (state.FamilyId != project.FamilyId)
                return Result<long>.Invalid("نوبت انتخاب‌شده متعلق به این خانواده نیست");

            // Lock rule: the time created for this appointment must carry the appointment's own values, and is linked now.
            await uow.AcquireExclusiveLockAsync(ScheduleLinkedTimeLock.SettingLockName(target.TenantId), ct);
            if (await ScheduleLinkedTimeLock.IsEnabledAsync(uow, target.TenantId, ct))
            {
                var source = await uow.Schedules.AsNoTracking().SingleAsync(x => x.Id == scheduleId.Value, ct);
                var linker = await ScheduleProjectLinker.LoadAsync(uow, [source], ct);
                if (!linker.TryGetLocation(source, out var locationId))
                    return Result<long>.Invalid("سالن یا لوکیشن نوبت مشخص نیست");
                var times = (project.ProjectTimes ?? []).ToList();
                var candidates = times.Where(x => ScheduleLinkedTimeLock.SameSlot(x, source)).ToList();
                if (candidates.Count == 0 && times.Count == 1)
                    candidates = times; // the only time of the project is the appointment's time
                if (candidates.Count != 1)
                    return Result<long>.Invalid(ScheduleLinkedTimeLock.ScheduleTimeUnknownMessage);
                // Product decision: the appointment's values replace whatever the form sent.
                ScheduleLinkedTimeLock.ApplySchedule(candidates[0], source, locationId);
                candidates[0].ScheduleId = source.Id;
            }
        }

        uow.Projects.Add(project);

        // First save generates project.Id and the time ids (needed by the links and queue rows below).
        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return saveResult.Failed<long>();

        // Staff SMS queue rows commit (or roll back) together with the project.
        await projectNotifications.StageAsync(project, before: null, ct);

        var assigned = await ExecutionAssignments.ApplyAsync(uow, currentTenantService.CurrentTenant.TenantId, currentUser.Role,
            project.ProjectProjectTypes.Select(x => x.ProjectTypeId).ToList(), executionTimes, ct);
        if (!assigned.Success)
            return assigned.Failed<long>();

        if (!scheduleId.HasValue)
            return await SaveWithReservationAsync(project.Id, executionTimes, ct);

        var schedule = await uow.Schedules
            .Include(x => x.Transactions)
            .Where(x => x.Id == scheduleId.Value)
            .SingleOrDefaultAsync(ct);
        if (schedule is null)
            return Result<long>.NotFound("نوبت انتخاب‌شده یافت نشد!");

        var time = project.ProjectTimes?.FirstOrDefault(x => x.ScheduleId == schedule.Id)
            ?? project.ProjectTimes?.FirstOrDefault(x => x.Date == schedule.Date && x.Time == schedule.Time);
        if (time != null)
            time.ScheduleId = schedule.Id;

        schedule.ProjectId = project.Id;

        foreach (var scheduleDeposit in schedule.Transactions
                     .Where(x => x.PayRegard == PayRegards.ScheduleDeposit && x.ProjectId == null))
        {
            scheduleDeposit.ProjectId = project.Id;
        }

        return await SaveWithReservationAsync(project.Id, executionTimes, ct);
    }

    private async Task<Result<long>> SaveWithReservationAsync(long projectId, List<ExecutionTimeInput> executionTimes,
        CancellationToken ct)
    {
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return saved.Failed<long>();

        // A time whose list the form sent is the user's explicit choice; only the others take the booking's performer.
        await ExecutionAssignments.ApplyReservationAsync(uow, currentTenantService.CurrentTenant.TenantId,
            executionTimes.Where(x => x.Requested == null).Select(x => x.Time).ToList(), ct);
        saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result<long>.Ok(projectId) : saved.Failed<long>();
    }
}

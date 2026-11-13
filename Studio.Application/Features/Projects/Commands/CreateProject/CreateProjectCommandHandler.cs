using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Products.Queries.GetSetting;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Events;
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
    ICurrentUserService currentUserService,
    IDomainEventDispatcher domainEventDispatcher,
    ICurrentTenantService currentTenantService,
    Features.Projects.IProjectAccessService projectAccess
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
        var persisted = await uow.ExecuteInTransactionAsync(txCt => PersistAsync(project, request.ScheduleId, txCt), ct);
        if (!persisted.Success)
        {
            project.ClearDomainEvents();
            return persisted;
        }

        // MAJ-02: events only after a successful commit.
        project.AddDomainEvent(new CreateOrUpdateProjectEvent
        {
            IsCreate = true,
            ProjectId = project.Id,
            ProjectStartDates = project.ProjectTimes.Select(x => new ProjectStartDateChangesEvent
            {
                IsStartDateChanged = true,
                StartDate = x.Date
            }).ToList()
        });
        await domainEventDispatcher.DispatchEventsAsync(project.DomainEvents, ct);
        project.ClearDomainEvents();

        return Result<long>.Ok(project.Id);
    }

    private async Task<Result<long>> PersistAsync(Project project, long? scheduleId, CancellationToken ct)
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
        }

        uow.Projects.Add(project);

        // First save generates project.Id (needed by the schedule/deposit links below).
        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return saveResult.Failed<long>();

        if (!scheduleId.HasValue)
            return Result<long>.Ok(project.Id);

        var schedule = await uow.Schedules
            .Include(x => x.Transactions)
            .Where(x => x.Id == scheduleId.Value)
            .SingleOrDefaultAsync(ct);
        if (schedule is null)
            return Result<long>.NotFound("نوبت انتخاب‌شده یافت نشد!");

        var time = project.ProjectTimes?.FirstOrDefault(x => x.Date == schedule.Date && x.Time == schedule.Time);
        if (time != null)
            time.ScheduleId = schedule.Id;

        schedule.ProjectId = project.Id;

        foreach (var scheduleDeposit in schedule.Transactions
                     .Where(x => x.PayRegard == PayRegards.ScheduleDeposit && x.ProjectId == null))
        {
            scheduleDeposit.ProjectId = project.Id;
        }

        saveResult = await uow.SaveChangesAsync(ct);
        return saveResult.Success ? Result<long>.Ok(project.Id) : saveResult.Failed<long>();
    }
}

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
    ICurrentTenantService currentTenantService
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
                .Where(x => request.ProjectTypeIds.Contains(x.RowId))
                .ToList();

            if (projectTypeAccess.Any(x => !x.CanView))
            {
                return Result<long>.Forbidden("شما مجوز ایجاد این نوع پروژه(ها) را ندارید!");
            }
        }

        #endregion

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

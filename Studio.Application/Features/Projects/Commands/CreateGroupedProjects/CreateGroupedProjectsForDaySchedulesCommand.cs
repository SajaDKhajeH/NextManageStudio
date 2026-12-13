using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Projects.Commands.CreateGroupedProjects;

/// <summary>
/// Dashboard "projects for the day's appointments": every group becomes exactly one project with one time per
/// appointment. All or nothing — one invalid appointment creates no project at all.
/// </summary>
public record CreateGroupedProjectsForDaySchedulesCommand(string Date, long LocationId, List<ScheduleGroupDto> Groups)
    : IRequest<Result<GroupedProjectsDto>>;

public record ScheduleGroupDto(long FamilyId, List<long> ScheduleIds);

public record GroupedProjectsDto(List<GroupedProjectDto> Projects);

public record GroupedProjectDto(long ProjectId, List<long> ScheduleIds);

public class CreateGroupedProjectsForDaySchedulesCommandValidator : AbstractValidator<CreateGroupedProjectsForDaySchedulesCommand>
{
    private const int MaxSchedules = 200;

    public CreateGroupedProjectsForDaySchedulesCommandValidator()
    {
        RuleFor(x => x.Date).Must(x => new PersianDate(x).IsValidDate).WithMessage("تاریخ معتبر نیست!");
        RuleFor(x => x.LocationId).GreaterThan(0).WithMessage("لوکیشن معتبر نیست");
        RuleFor(x => x.Groups)
            .Must(groups => groups is { Count: > 0 }
                && groups.All(g => g != null && g.FamilyId > 0 && g.ScheduleIds is { Count: > 0 })
                && groups.Sum(g => g.ScheduleIds.Count) <= MaxSchedules
                && groups.SelectMany(g => g.ScheduleIds).Distinct().Count() == groups.Sum(g => g.ScheduleIds.Count))
            .WithMessage("گروه‌بندی نوبت‌ها معتبر نیست");
    }
}

public class CreateGroupedProjectsForDaySchedulesCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService tenantService,
    IDomainEventDispatcher domainEventDispatcher,
    IProjectAccessService projectAccess,
    IProjectNotifications projectNotifications)
    : IRequestHandler<CreateGroupedProjectsForDaySchedulesCommand, Result<GroupedProjectsDto>>
{
    public async Task<Result<GroupedProjectsDto>> Handle(CreateGroupedProjectsForDaySchedulesCommand request, CancellationToken ct)
    {
        var date = new PersianDate(request.Date).Date;

        var statusId = await uow.ProjectStatuses.OrderBy(x => x.Priority).Select(x => x.Id).FirstOrDefaultAsync(ct);
        if (statusId == 0)
            return Result<GroupedProjectsDto>.Failed("لطفاً ابتدا وضعیت های پروژه را تعریف کنید!");

        var projects = new List<Project>();
        var persisted = await uow.ExecuteInTransactionAsync(async txCt =>
        {
            // APP-104: serialize with the other ways of linking this day's appointments, then read them.
            await uow.AcquireExclusiveLockAsync(ScheduleProjectLock.For(tenantService.CurrentTenant.TenantId, date), txCt);

            var ids = request.Groups.SelectMany(g => g.ScheduleIds).ToList();
            var schedules = await uow.Schedules
                .Include(x => x.Transactions)
                .Where(x => ids.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, txCt);

            var linker = await ScheduleProjectLinker.LoadAsync(uow, schedules.Values, txCt);
            var invalid = Validate(request, date, schedules, linker);
            if (!invalid.Success)
                return invalid;

            var access = await projectAccess.CanUseProjectTypesAsync(
                schedules.Values.Select(x => x.PhotoTopicId).Distinct().ToList(), txCt);
            if (!access.Success)
                return access;

            foreach (var group in request.Groups)
            {
                var members = group.ScheduleIds.Select(id => schedules[id]).OrderBy(x => x.Time).ThenBy(x => x.Id).ToList();
                var project = new Project
                {
                    FamilyId = group.FamilyId,
                    StatusId = statusId,
                    ProjectTimes = members.Select(linker.NewTime).ToList(),
                    ProjectProjectTypes = members.Select(x => x.PhotoTopicId).Distinct()
                        .Select(typeId => new ProjectProjectType { ProjectTypeId = typeId })
                        .ToList()
                };
                uow.Projects.Add(project);
                members.ForEach(schedule => ScheduleProjectLinker.Link(schedule, project));
                projects.Add(project);
            }

            var saved = await uow.SaveChangesAsync(txCt);
            if (!saved.Success)
                return saved;

            // Each time takes the reservation performer of its own appointment.
            await Features.Execution.ExecutionAssignments.ApplyReservationAsync(uow, tenantService.CurrentTenant.TenantId,
                projects.SelectMany(x => x.ProjectTimes).ToList(), txCt);
            // Staff SMS queue rows need the generated ids; staged and saved in the same transaction.
            foreach (var project in projects)
                await projectNotifications.StageAsync(project, before: null, txCt);
            return await uow.SaveChangesAsync(txCt);
        }, ct);

        if (!persisted.Success)
            return persisted.Failed<GroupedProjectsDto>();

        foreach (var project in projects)
        {
            await domainEventDispatcher.DispatchEventsAsync(project.DomainEvents, ct);
            project.ClearDomainEvents();
        }

        // Same order as the request groups.
        return Result<GroupedProjectsDto>.Ok(new GroupedProjectsDto(
            projects.Select((project, i) => new GroupedProjectDto(project.Id, request.Groups[i].ScheduleIds)).ToList()));
    }

    private static Result Validate(CreateGroupedProjectsForDaySchedulesCommand request, string date,
        IReadOnlyDictionary<long, Schedule> schedules, ScheduleProjectLinker linker)
    {
        foreach (var group in request.Groups)
        {
            foreach (var id in group.ScheduleIds)
            {
                if (!schedules.TryGetValue(id, out var schedule))
                    return Result.NotFound("یکی از نوبت‌ها یافت نشد؛ فهرست را به‌روز کنید");
                if (schedule.ProjectId != null)
                    return Result.Conflict("برای یکی از نوبت‌ها قبلاً پروژه ثبت شده است؛ فهرست را به‌روز کنید");
                if (schedule.IsCanceled)
                    return Result.Conflict("یکی از نوبت‌ها لغو شده است؛ فهرست را به‌روز کنید");
                if (schedule.FamilyId != group.FamilyId || schedule.Date?.Trim() != date)
                    return Result.Invalid("نوبت‌های یک گروه باید متعلق به همان مشتری و همان روز باشند");
                if (!linker.TryGetLocation(schedule, out var locationId) || locationId != request.LocationId)
                    return Result.Invalid("سالن یکی از نوبت‌ها در لوکیشن انتخاب‌شده نیست");
            }
        }
        return Result.Ok();
    }
}

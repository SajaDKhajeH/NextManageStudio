using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Notifications;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.Projects.Commands.AttachScheduleToProject;

/// <summary>Adds an appointment to an existing project of the same customer, as one more project time.</summary>
public record AttachScheduleToProjectCommand(long ScheduleId, long ProjectId) : IRequest<Result<AttachScheduleToProjectDto>>;

public record AttachScheduleToProjectDto(long ScheduleId, long ProjectId);

public class AttachScheduleToProjectCommandHandler(
    IStudioUnitOfWork uow,
    IProjectAccessService projectAccess,
    IProjectNotifications projectNotifications)
    : IRequestHandler<AttachScheduleToProjectCommand, Result<AttachScheduleToProjectDto>>
{
    public async Task<Result<AttachScheduleToProjectDto>> Handle(AttachScheduleToProjectCommand request, CancellationToken ct)
    {
        var access = await projectAccess.CanAccessProjectAsync(request.ProjectId, ct);
        if (!access.Success)
            return access.Failed<AttachScheduleToProjectDto>();

        return await uow.ExecuteInTransactionAsync(txCt => AttachAsync(request, txCt), ct);
    }

    private async Task<Result<AttachScheduleToProjectDto>> AttachAsync(AttachScheduleToProjectCommand request, CancellationToken ct)
    {
        var target = await uow.Schedules.AsNoTracking()
            .Where(x => x.Id == request.ScheduleId)
            .Select(x => new { x.TenantId, x.Date })
            .SingleOrDefaultAsync(ct);
        if (target == null)
            return Result<AttachScheduleToProjectDto>.NotFound("نوبت انتخاب‌شده یافت نشد!");

        // APP-104: the same lock as project creation, so an appointment cannot end up in two projects.
        await uow.AcquireExclusiveLockAsync(ScheduleProjectLock.For(target.TenantId, target.Date), ct);

        var schedule = await uow.Schedules
            .Include(x => x.Transactions)
            .SingleAsync(x => x.Id == request.ScheduleId, ct);
        var done = Result<AttachScheduleToProjectDto>.Ok(new AttachScheduleToProjectDto(schedule.Id, request.ProjectId));
        if (schedule.ProjectId == request.ProjectId)
            return done; // repeated request
        if (schedule.ProjectId != null)
            return Result<AttachScheduleToProjectDto>.Conflict("این نوبت قبلاً به پروژه دیگری متصل شده است");
        if (schedule.IsCanceled)
            return Result<AttachScheduleToProjectDto>.Invalid("نوبت انتخاب‌شده لغو شده است");

        var project = await uow.Projects
            .Include(x => x.ProjectProjectTypes)
            .Include(x => x.ProjectTimes)
                .ThenInclude(x => x.Staffs)
            .SingleAsync(x => x.Id == request.ProjectId, ct);
        if (project.FamilyId != schedule.FamilyId)
            return Result<AttachScheduleToProjectDto>.Invalid("نوبت انتخاب‌شده متعلق به مشتری این پروژه نیست");
        if (project.IsFailed)
            return Result<AttachScheduleToProjectDto>.Invalid("این پروژه ناموفق ثبت شده است");

        var typeAccess = await projectAccess.CanUseProjectTypesAsync([schedule.PhotoTopicId], ct);
        if (!typeAccess.Success)
            return typeAccess.Failed<AttachScheduleToProjectDto>();

        var linker = await ScheduleProjectLinker.LoadAsync(uow, [schedule], ct);
        if (!linker.TryGetLocation(schedule, out _))
            return Result<AttachScheduleToProjectDto>.Invalid("برای اتصال نوبت به پروژه، سالن و لوکیشن نوبت باید مشخص باشد");

        var teamBefore = ProjectTeamSnapshot.Capture(project);

        await uow.AcquireExclusiveLockAsync(ScheduleLinkedTimeLock.SettingLockName(schedule.TenantId), ct);
        var lockEnabled = await ScheduleLinkedTimeLock.IsEnabledAsync(uow, schedule.TenantId, ct);

        // A time left linked to this appointment after it was removed from another project no longer owns it.
        var staleTimes = await uow.ProjectTimes
            .Where(x => x.ScheduleId == schedule.Id && x.ProjectId != project.Id)
            .ToListAsync(ct);
        // With the lock on, a link is never dropped silently: the owner decides how such a time is released.
        if (lockEnabled && staleTimes.Count > 0)
            return Result<AttachScheduleToProjectDto>.Conflict("این نوبت هنوز به تایمی در پروژه‌ی دیگری متصل است و طبق تنظیمات مجموعه قابل انتقال نیست.");
        staleTimes.ForEach(x => x.ScheduleId = null);

        // A time already entered by hand for this very slot is linked instead of being duplicated.
        var existing = project.ProjectTimes.FirstOrDefault(x => x.ScheduleId == schedule.Id)
            ?? project.ProjectTimes.FirstOrDefault(x => x.ScheduleId == null
                && x.Date == schedule.Date && x.Time == schedule.Time && x.HallId == schedule.HallId);
        if (existing != null)
        {
            existing.Schedule = schedule;
            if (lockEnabled && existing.ScheduleId != schedule.Id)
            {
                // A manual time becomes appointment-derived: its protected values come from the appointment.
                linker.TryGetLocation(schedule, out var locationId);
                existing.LocationId = locationId;
                existing.Duration = schedule.Duration > 0 ? schedule.Duration : null;
            }
        }
        else
            project.ProjectTimes.Add(linker.NewTime(schedule));

        if (project.ProjectProjectTypes.All(x => x.ProjectTypeId != schedule.PhotoTopicId))
            project.ProjectProjectTypes.Add(new ProjectProjectType { ProjectTypeId = schedule.PhotoTopicId });

        ScheduleProjectLinker.Link(schedule, project);

        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return saved.Failed<AttachScheduleToProjectDto>();

        await Features.Execution.ExecutionAssignments.ApplyReservationAsync(uow, schedule.TenantId,
            project.ProjectTimes.Where(x => x.ScheduleId == schedule.Id).ToList(), ct);
        await projectNotifications.StageAsync(project, teamBefore, ct);
        saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? done : saved.Failed<AttachScheduleToProjectDto>();
    }
}

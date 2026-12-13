using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Notifications;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Projects.Commands.CreateProjectsForDaySchedules;

public record CreateProjectsForDaySchedulesCommand(
    string Date,
    long HallId
) : IRequest<Result<string>>;

public class CreateProjectsForDaySchedulesHandler(
    IStudioUnitOfWork uow,
        IDomainEventDispatcher domainEventDispatcher, IProjectAccessService projectAccess,
        IProjectNotifications projectNotifications)
    : IRequestHandler<CreateProjectsForDaySchedulesCommand, Result<string>>
{
    public async Task<Result<string>> Handle(
        CreateProjectsForDaySchedulesCommand request,
        CancellationToken ct
)
    {
        var persianDate = new PersianDate(request.Date);
        if (!persianDate.HasDate)
        {
            return Result<string>.Failed("تاریخ معتبر نیست!");
        }
        var shamsiDate = persianDate.Date;
        var dateOnly = persianDate.MiladiDateOnly;


        // 1) پیش‌نیاز: داشتن حداقل یک وضعیت پروژه
        var projectStatusId = await uow.ProjectStatuses
            .OrderBy(x => x.Priority)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(ct);

        if (projectStatusId == 0)
        {
            return Result<string>.Failed("لطفاً ابتدا وضعیت های پروژه را تعریف کنید!");
        }

        var locationId = (await uow.Items
            .Where(x => x.Id == request.HallId)
            .Select(x => x.ParentId)
            .SingleOrDefaultAsync(ct)) ?? 0;

        if (locationId == 0)
        {
            return Result<string>.Failed("لوکیشنی برای این سالن یافت نشد!");
        }

        var schedulesWithoutProject = await uow.Schedules
            .Include(x => x.Transactions)
            .Where(x => !x.IsCanceled)
            .Where(x => x.Date == shamsiDate)
            .Where(x => x.ProjectId == null)
            .Where(x => x.HallId == request.HallId)
            .ToListAsync(ct);

        if (!schedulesWithoutProject.Any())
        {
            return Result<string>.Failed("نوبت بدون پروژه برای امروز و این سالن وجود ندارد!");
        }

        // SEC-P03: project TYPE ids, checked once for the whole batch (all-or-nothing, as before).
        var access = await projectAccess.CanUseProjectTypesAsync(
            schedulesWithoutProject.Select(x => x.PhotoTopicId).Distinct().ToList(), ct);
        if (!access.Success)
        {
            return access.Failed<string>();
        }

        // APP-105: the day's shifts (with staff) are loaded once, not once per schedule.
        var shifts = await uow.StudioWorkDays
            .AsNoTracking()
            .Where(x => x.HallId == request.HallId)
            .Where(x => x.MiladiDate == dateOnly)
            .SelectMany(x => x.Shifts)
            .Include(x => x.Staffs)
            .ToListAsync(ct);

        var projects = new List<Project>();
        // APP-105: one transaction, one SaveChanges; links through navigations; no catch-all (the global handler
        // deals with infrastructure failures, and nothing is rolled back after a commit).
        var persisted = await uow.ExecuteInTransactionAsync(async txCt =>
        {
            // APP-104: serialize with other batches and with CreateProject for this day, then keep only the
            // schedules that are still free. (Scalar projection: a tracked re-query would return the stale instances.)
            await uow.AcquireExclusiveLockAsync(ScheduleProjectLock.For(schedulesWithoutProject[0].TenantId, shamsiDate), txCt);
            var candidateIds = schedulesWithoutProject.Select(x => x.Id).ToList();
            var stillFreeIds = (await uow.Schedules.AsNoTracking()
                .Where(x => candidateIds.Contains(x.Id) && x.ProjectId == null && !x.IsCanceled)
                .Select(x => x.Id)
                .ToListAsync(txCt)).ToHashSet();
            var schedules = schedulesWithoutProject.Where(x => stillFreeIds.Contains(x.Id)).ToList();
            if (schedules.Count == 0)
            {
                return Result.Conflict("نوبت‌های این روز همزمان به پروژه متصل شدند؛ لطفاً صفحه را بارگذاری مجدد کنید.");
            }

            foreach (var schedule in schedules)
            {
                var pt = new ProjectTime
                {
                    Date = schedule.Date,
                    Time = schedule.Time,
                    HallId = request.HallId,
                    LocationId = locationId,
                    Duration = schedule.Duration > 0 ? schedule.Duration : null,
                    Schedule = schedule
                };

                var shift = shifts.SingleOrDefault(x => x.StartTime <= schedule.Time && x.EndTime >= schedule.Time);
                if (shift != null)
                {
                    pt.Staffs = shift.Staffs.Select(x => new ProjectStaff
                    {
                        Fee = IranianMoney.Empty,
                        StaffUserRoleId = x.StaffUserRoleId
                    }).ToList();
                }

                var project = new Project
                {
                    Code = null,
                    FamilyId = schedule.FamilyId,
                    StatusId = projectStatusId,
                    ProjectTimes = new List<ProjectTime> { pt },
                    ProjectProjectTypes = new List<ProjectProjectType>
                    {
                        new ProjectProjectType { ProjectTypeId = schedule.PhotoTopicId }
                    }
                };

                uow.Projects.Add(project);
                schedule.Project = project;
                foreach (var deposit in schedule.Transactions.Where(x => x.PayRegard == PayRegards.ScheduleDeposit && x.ProjectId == null))
                {
                    deposit.Project = project;
                }
                projects.Add(project);
            }

            var saved = await uow.SaveChangesAsync(txCt);
            if (!saved.Success)
                return saved;

            // Each time takes the reservation performer of its own appointment.
            await Features.Execution.ExecutionAssignments.ApplyReservationAsync(uow, schedules[0].TenantId,
                projects.SelectMany(x => x.ProjectTimes).ToList(), txCt);
            // Staff SMS queue rows need the generated ids; staged and saved in the same transaction.
            foreach (var project in projects)
                await projectNotifications.StageAsync(project, before: null, txCt);
            return await uow.SaveChangesAsync(txCt);
        }, ct);

        if (!persisted.Success)
        {
            return persisted.Failed<string>();
        }

        // MAJ-02: events only after a successful commit, from the in-memory projects.
        foreach (var project in projects)
        {
            await domainEventDispatcher.DispatchEventsAsync(project.DomainEvents, ct);
            project.ClearDomainEvents();
        }

        return Result<string>.Ok(string.Join(",", projects.Select(x => x.Id)));
    }
}

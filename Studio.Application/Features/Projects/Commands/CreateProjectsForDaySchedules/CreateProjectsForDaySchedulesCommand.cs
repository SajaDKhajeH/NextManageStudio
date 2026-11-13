using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Events;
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
        IDomainEventDispatcher domainEventDispatcher,
    ICurrentUserService currentUserService,
    Features.Projects.IProjectAccessService projectAccess)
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

        var hasShiftToday = await uow.StudioWorkDays
                .Include(x => x.Shifts).ThenInclude(x => x.Staffs)
                .Where(x => x.HallId == request.HallId)
                .Where(x => x.MiladiDate == dateOnly)
                .AnyAsync(ct);



        Result saveResult;

        var projectIds = new List<long>();
        await using var transaction = await uow.BeginTransactionAsync(ct);

        try
        {
            // APP-104: serialize with other batches and with CreateProject for this day, then keep only the schedules
            // that are still free. (Scalar projection: a tracked re-query would return the stale instances.)
            await uow.AcquireExclusiveLockAsync(ScheduleProjectLock.For(schedulesWithoutProject[0].TenantId, shamsiDate), ct);
            var candidateIds = schedulesWithoutProject.Select(x => x.Id).ToList();
            var stillFreeIds = (await uow.Schedules.AsNoTracking()
                .Where(x => candidateIds.Contains(x.Id) && x.ProjectId == null && !x.IsCanceled)
                .Select(x => x.Id)
                .ToListAsync(ct)).ToHashSet();
            schedulesWithoutProject = schedulesWithoutProject.Where(x => stillFreeIds.Contains(x.Id)).ToList();
            if (schedulesWithoutProject.Count == 0)
            {
                await transaction.RollbackAsync(ct);
                return Result<string>.Conflict("نوبت‌های این روز همزمان به پروژه متصل شدند؛ لطفاً صفحه را بارگذاری مجدد کنید.");
            }

            foreach (var schedule in schedulesWithoutProject)
            {

                var pt = new ProjectTime
                {
                    Date = schedule.Date,
                    Time = schedule.Time,
                    HallId = request.HallId,
                    LocationId = locationId,
                    LocationRentalCost = IranianMoney.Empty
                };

                if (hasShiftToday)
                {
                    var shifts = await uow.StudioWorkDays
                        .Include(x => x.Shifts).ThenInclude(x => x.Staffs)
                        .Where(x => x.HallId == request.HallId)
                        .Where(x => x.MiladiDate == dateOnly)
                        .SelectMany(x => x.Shifts)
                        .ToListAsync(ct);
                    var shift = shifts.SingleOrDefault(x => x.StartTime <= schedule.Time && x.EndTime >= schedule.Time);
                    if (shift != null)
                    {
                        pt.Staffs = shift.Staffs.Select(x => new ProjectStaff
                        {
                            Fee = IranianMoney.Empty,
                            StaffUserRoleId = x.StaffUserRoleId
                        }).ToList();
                    }
                }

                var project = new Project
                {
                    Code = null,
                    FamilyId = schedule.FamilyId,
                    StatusId = projectStatusId,
                    ProjectTimes = new List<ProjectTime>
                {
                    pt
                },
                    ProjectProjectTypes = new List<ProjectProjectType>
                {
                    new ProjectProjectType
                    {
                        ProjectTypeId = schedule.PhotoTopicId
                    }
                }
                };

                // SEC-P03: compare project TYPE ids (the old check compared ProjectProjectType.Id, always 0, and never
                // denied). The denied list is loaded once per request by the access service.
                var access = await projectAccess.CanUseProjectTypesAsync([schedule.PhotoTopicId], ct);
                if (!access.Success)
                {
                    await transaction.RollbackAsync(ct);
                    return access.Failed<string>();
                }

                uow.Projects.Add(project);

                saveResult = await uow.SaveChangesAsync(ct);
                if (!saveResult.Success)
                {
                    await transaction.RollbackAsync(ct);
                    return Result<string>.Failed(saveResult.Message);
                }
                schedule.ProjectId = project.Id;

                var scheduleDeposits = schedule.Transactions.Where(x => x.PayRegard == PayRegards.ScheduleDeposit && x.ProjectId == null).ToList();
                foreach (var scheduleDeposit in scheduleDeposits)
                {
                    scheduleDeposit.ProjectId = project.Id;
                }
                projectIds.Add(project.Id);

                saveResult = await uow.SaveChangesAsync(ct);
                if (!saveResult.Success)
                {
                    await transaction.RollbackAsync(ct);
                    return Result<string>.Failed(saveResult.Message);
                }
            }


            await transaction.CommitAsync(ct);

            var projects = await uow.Projects
                .Where(x => projectIds.Contains(x.Id))
                .ToListAsync(ct);
            foreach (var project in projects)
            {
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
            }
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            return Result<string>.Failed(ex.Message);
        }
        return Result<string>.Ok(string.Join(",", projectIds));
    }
}

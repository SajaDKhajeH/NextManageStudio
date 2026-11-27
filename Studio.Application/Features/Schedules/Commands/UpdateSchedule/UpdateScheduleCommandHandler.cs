using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Schedules.Commands.UpdateSchedule;

internal sealed class UpdateScheduleCommandHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow,
    IScheduleNotifications appointmentNotifications)
: IRequestHandler<UpdateScheduleCommand, Result<long>>
{

    public async Task<Result<long>> Handle(UpdateScheduleCommand request, CancellationToken ct)
    {
        var persianDate = new PersianDate(request.Date);

        // CRIT-06 / CRIT-07: same booking lock as CreateSchedule for the target day; early returns roll back.
        var operationId = Guid.NewGuid();
        await using var transaction = await uow.BeginTransactionAsync(ct);
        await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(currentTenantService.CurrentTenant.TenantId), ct);
        await uow.AcquireExclusiveLockAsync(
            ScheduleBookingLock.For(currentTenantService.CurrentTenant.TenantId, persianDate.Date), ct);

        // APP-201: load first (NotFound instead of a SingleAsync 500). The hall is not changed by an update (the client
        // sends the hall selected in the page header, not the schedule's), so availability is checked against the hall
        // the schedule actually occupies — the check used request.HallId and could double-book the real hall.
        var schedule = await uow.Schedules
            .Include(x => x.PhotoTopic)
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (schedule == null)
        {
            return Result<long>.NotFound("نوبتی با این شناسه یافت نشد");
        }
        var hallId = schedule.HallId;

        // APP-203: a given but unparseable time is an error, not "no time" (which skipped every availability check).
        TimeSpan? time = null;
        if (!string.IsNullOrWhiteSpace(request.Time))
        {
            if (!ScheduleTimeRules.TryParseTime(request.Time, out var parsedTime))
            {
                return Result<long>.Invalid("ساعت نوبت معتبر نیست");
            }
            time = parsedTime;
        }

        if (time.HasValue)
        {
            var requestStart = time.Value;
            var requestEnd = requestStart.Add(TimeSpan.FromMinutes(request.Duration));

            var isReserved = await uow.Schedules.IsSlotTakenAsync(
                persianDate.Date, requestStart, requestEnd, hallId, ct, excludeScheduleId: request.Id);
            if (isReserved)
            {
                return Result<long>.Conflict("این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است");
            }

            // Same family rule as booking (was missing on reschedule).
            var familyHasOverlap = await uow.Schedules.FamilyHasOverlapAsync(
                persianDate.Date, requestStart, requestEnd, request.FamilyId, ct, excludeScheduleId: request.Id);
            if (familyHasOverlap)
            {
                return Result<long>.Conflict("برای این خانواده در این بازه زمانی، نوبت دیگری ثبت شده!");
            }

            // APP-201: the same working-time rule as CreateSchedule (the inverted "if (isShiftValidated)" applied the
            // tenant hours only after a shift had matched, and never when no shift was configured).
            var workingTime = await ScheduleAvailability.ValidateWorkingTimeAsync(
                uow, currentTenantService.CurrentTenant.TenantId, hallId,
                persianDate.MiladiDate.HasValue ? persianDate.MiladiDateOnly : null,
                requestStart, requestEnd, request.Duration, ct);
            if (!workingTime.Success)
            {
                return workingTime.Failed<long>();
            }
        }
        var before = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], ct);
        schedule.Date = persianDate.Date;
        schedule.MiladiDate = persianDate.MiladiDate.Value;
        schedule.Description = request.Desc;
        schedule.Duration = request.Duration;
        schedule.FamilyId = request.FamilyId;
        schedule.RequiredGetDeposit = request.RequiredGetDeposit;
        // The hall is kept (see above).
        schedule.PhotoTopicId = request.PhotoTopicId.Value;
        schedule.Time = time;
        schedule.ProjectId = request.ProjectId;

        // Sync ProjectTime if ProjectId is provided
        if (schedule.ProjectId.HasValue)
        {
            var existingProjectTime = await uow.ProjectTimes
                .Include(x => x.Staffs)
                .FirstOrDefaultAsync(x => x.ScheduleId == schedule.Id, ct);

            if (existingProjectTime != null)
            {
                // Update the matching ProjectTime
                existingProjectTime.Date = schedule.Date;
                existingProjectTime.Time = schedule.Time;
                existingProjectTime.LocationId = schedule.LocationId ?? 0;
                existingProjectTime.HallId = schedule.HallId ?? 0;

                // Re-sync staff if HallId/Time changed
                if (schedule.HallId.HasValue && schedule.Time.HasValue && schedule.MiladiDate != default)
                {
                    // Clear existing staff and re-assign from shift
                    existingProjectTime.Staffs.Clear();

                    var miladiDateOnly = DateOnly.FromDateTime(schedule.MiladiDate);
                    var workDay = await uow.StudioWorkDays
                        .Include(x => x.Shifts)
                            .ThenInclude(s => s.Staffs)
                        .FirstOrDefaultAsync(x => x.HallId == schedule.HallId.Value && x.MiladiDate == miladiDateOnly, ct);

                    if (workDay != null && !workDay.IsOff && workDay.Shifts != null)
                    {
                        var requestStart = schedule.Time.Value;
                        var requestEnd = requestStart.Add(TimeSpan.FromMinutes(schedule.Duration));

                        var matchedShift = workDay.Shifts.FirstOrDefault(s =>
                            requestStart >= s.StartTime && requestEnd <= s.EndTime);

                        if (matchedShift != null && matchedShift.Staffs != null && matchedShift.Staffs.Any())
                        {
                            foreach (var shiftStaff in matchedShift.Staffs)
                            {
                                var projectStaff = new ProjectStaff
                                {
                                    TenantId = currentTenantService.CurrentTenant.TenantId,
                                    ProjectTimeId = existingProjectTime.Id,
                                    StaffUserRoleId = shiftStaff.StaffUserRoleId,
                                    Fee = new IranianMoney(0)
                                };
                                existingProjectTime.Staffs.Add(projectStaff);
                            }
                        }
                    }
                }
            }
            else
            {

                // APP-201: a project time needs a hall and its location (was locationId.Value / request.HallId.Value → 500).
                if (!schedule.HallId.HasValue)
                {
                    return Result<long>.Invalid("برای اتصال نوبت به پروژه، سالن نوبت باید مشخص باشد");
                }
                var locationId = schedule.LocationId ?? await uow.Items
                    .Where(x => x.Id == schedule.HallId.Value)
                    .Select(x => x.ParentId)
                    .FirstOrDefaultAsync(ct);
                if (!locationId.HasValue)
                {
                    return Result<long>.Invalid("لوکیشنی برای سالن این نوبت یافت نشد!");
                }

                // Create new ProjectTime if not exists
                var projectTime = new ProjectTime
                {
                    TenantId = currentTenantService.CurrentTenant.TenantId,
                    ProjectId = schedule.ProjectId.Value,
                    ScheduleId = schedule.Id,
                    Date = schedule.Date,
                    Time = schedule.Time,
                    LocationId = locationId.Value,
                    HallId = schedule.HallId.Value,
                    LocationRentalCost = new IranianMoney(0),
                    StaffsActive = true,
                    Staffs = new List<ProjectStaff>()
                };

                // Find matching shift staff if HallId and Time are available
                if (schedule.HallId.HasValue && schedule.Time.HasValue && schedule.MiladiDate != default)
                {
                    var miladiDateOnly = DateOnly.FromDateTime(schedule.MiladiDate);
                    var workDay = await uow.StudioWorkDays
                        .Include(x => x.Shifts)
                            .ThenInclude(s => s.Staffs)
                        .FirstOrDefaultAsync(x => x.HallId == schedule.HallId.Value && x.MiladiDate == miladiDateOnly, ct);

                    if (workDay != null && !workDay.IsOff && workDay.Shifts != null)
                    {
                        var requestStart = schedule.Time.Value;
                        var requestEnd = requestStart.Add(TimeSpan.FromMinutes(schedule.Duration));

                        var matchedShift = workDay.Shifts.FirstOrDefault(s =>
                            requestStart >= s.StartTime && requestEnd <= s.EndTime);

                        if (matchedShift != null && matchedShift.Staffs != null && matchedShift.Staffs.Any())
                        {
                            foreach (var shiftStaff in matchedShift.Staffs)
                            {
                                var projectStaff = new ProjectStaff
                                {
                                    TenantId = currentTenantService.CurrentTenant.TenantId,
                                    ProjectTimeId = projectTime.Id,
                                    StaffUserRoleId = shiftStaff.StaffUserRoleId,
                                    Fee = new IranianMoney(0)
                                };
                                projectTime.Staffs.Add(projectStaff);
                            }
                        }
                    }
                }

                uow.ProjectTimes.Add(projectTime);
            }
        }

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return result.Failed<long>();

        var after = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], ct);
        await appointmentNotifications.StageAsync(before, after, operationId, ct);
        result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return result.Failed<long>();
        await transaction.CommitAsync(ct);

        return Result<long>.Ok(schedule.Id);
    }
}

using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities.Projects;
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

        // APP-201: load first (NotFound instead of a SingleAsync 500).
        var schedule = await uow.Schedules
            .Include(x => x.PhotoTopic)
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (schedule == null)
        {
            return Result<long>.NotFound("نوبتی با این شناسه یافت نشد");
        }

        // An unchanged (possibly since deactivated) method is not re-checked.
        if (request.BookingMethodId is { } bookingMethodId && bookingMethodId != schedule.BookingMethodId
            && !await ScheduleBookingMethod.IsSelectableAsync(uow, bookingMethodId, ct))
        {
            return Result<long>.Invalid(ScheduleBookingMethod.InvalidMessage);
        }

        // An unchanged performer is not re-checked (eligibility changes affect new choices only).
        if (request.ReservationPersonnelId is { } reservationId && reservationId != schedule.ReservationPersonnelId
            && !await ReservationPerformer.IsSelectableAsync(uow, reservationId, ct))
        {
            return Result<long>.Invalid(ReservationPerformer.InvalidMessage);
        }

        // Calculate LocationId from HallId (hall's parent item is the location).
        // This mirrors the logic in CreateScheduleCommandHandler.
        long? locationId = null;
        if (request.HallId.HasValue)
        {
            locationId = await uow.Items
                .Where(x => x.Id == request.HallId.Value)
                .Select(x => x.ParentId)
                .SingleAsync(ct);
        }

        // Validate that the provided HallId belongs to the calculated LocationId.
        // If LocationId is set but the hall's parent doesn't match, clear LocationId
        // so the backend can derive it, or return an error if we need explicit validation.
        if (locationId.HasValue && schedule.LocationId.HasValue && schedule.LocationId.Value != locationId.Value)
        {
            // Hall belongs to a different location than the one currently set.
            // For a move operation, we update both; for a pure update, we keep the hall's location.
            // We'll derive LocationId from HallId below.
        }

        schedule.LocationId = locationId;

        // The hall is kept unless explicitly changed via request.HallId.
        // If request.HallId is provided, use it; otherwise keep the existing hall.
        var newHallId = request.HallId ?? schedule.HallId;
        var previousHallId = schedule.HallId;
        schedule.HallId = newHallId;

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
                persianDate.Date, requestStart, requestEnd, schedule.HallId, ct, excludeScheduleId: request.Id)
                || await uow.IsSlotHeldAsync(persianDate.Date, requestStart, requestEnd, schedule.HallId, ct);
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
                uow, currentTenantService.CurrentTenant.TenantId, schedule.HallId,
                persianDate.MiladiDate.HasValue ? persianDate.MiladiDateOnly : null,
                requestStart, requestEnd, request.Duration, ct);
            if (!workingTime.Success)
            {
                return workingTime.Failed<long>();
            }
        }
        var previousPerformerId = schedule.ReservationPersonnelId;
        var sessionMoved = schedule.Date != persianDate.Date || schedule.Time != time || schedule.HallId != previousHallId
            || schedule.Duration != request.Duration;
        var timeCreated = false;
        var before = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], ct);
        schedule.Date = persianDate.Date;
        schedule.MiladiDate = persianDate.MiladiDate.Value;
        schedule.Description = request.Desc;
        schedule.Duration = request.Duration;
        schedule.FamilyId = request.FamilyId;
        schedule.RequiredGetDeposit = request.RequiredGetDeposit;
        // The hall is kept (see above).
        schedule.PhotoTopicId = request.PhotoTopicId.Value;
        if (request.BookingMethodSpecified)
            schedule.BookingMethodId = request.BookingMethodId;
        if (request.MinimumPhotoCountSpecified)
            schedule.MinimumPhotoCount = request.MinimumPhotoCount;
        if (request.ReservationPersonnelSpecified)
            schedule.ReservationPersonnelId = request.ReservationPersonnelId;
        schedule.Time = time;
        // Lock rule: moving the appointment to another project (or out of its project) would orphan its linked time.
        if (schedule.ProjectId != request.ProjectId && !schedule.IsCanceled
            && await ScheduleLinkedTimeLock.IsEnabledAsync(uow, currentTenantService.CurrentTenant.TenantId, ct)
            && await uow.ProjectTimes.AnyAsync(x => x.ScheduleId == schedule.Id && x.ProjectId != request.ProjectId, ct))
        {
            return Result<long>.Conflict("این نوبت به تایمی در پروژه متصل است و طبق تنظیمات مجموعه، تغییر پروژه‌ی آن امکان‌پذیر نیست.");
        }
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
                // With the lock on the project page cannot edit the duration, so the appointment drives it;
                // otherwise a value typed on the project page wins and only an empty duration is taken from the schedule.
                if (await ScheduleLinkedTimeLock.IsEnabledAsync(uow, currentTenantService.CurrentTenant.TenantId, ct))
                    existingProjectTime.Duration = schedule.Duration > 0 ? schedule.Duration : null;
                else
                    existingProjectTime.Duration ??= schedule.Duration > 0 ? schedule.Duration : null;

                // Another hall, day or hour means another shift. An edit that moves nothing keeps the team and its fees.
                if (sessionMoved && schedule.HallId.HasValue && schedule.Time.HasValue && schedule.MiladiDate != default)
                {
                    // Clear existing staff and re-assign from shift; who took the booking does not depend on the shift.
                    var reservation = await ReservationPerformer.HolderIdsAsync(uow, userId: null, ct);
                    foreach (var row in existingProjectTime.Staffs.Where(x => !reservation.Contains(x.StaffUserRoleId)).ToList())
                        existingProjectTime.Staffs.Remove(row);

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
                            foreach (var shiftStaff in matchedShift.Staffs.Where(x => existingProjectTime.Staffs.All(s => s.StaffUserRoleId != x.StaffUserRoleId)))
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
                var derivedLocationId = schedule.LocationId ?? await uow.Items
                    .Where(x => x.Id == schedule.HallId.Value)
                    .Select(x => x.ParentId)
                    .FirstOrDefaultAsync(ct);
                if (!derivedLocationId.HasValue)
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
                    Duration = schedule.Duration > 0 ? schedule.Duration : null,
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
                timeCreated = true;
            }
        }

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return result.Failed<long>();

        if (timeCreated || previousPerformerId != schedule.ReservationPersonnelId)
            await ReservationPerformer.ReplaceAsync(uow, schedule.Id,
                previousPerformerId != schedule.ReservationPersonnelId ? previousPerformerId : null, ct);

        var after = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], ct);
        await appointmentNotifications.StageAsync(before, after, operationId, ct);
        result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return result.Failed<long>();
        await transaction.CommitAsync(ct);

        return Result<long>.Ok(schedule.Id);
    }
}

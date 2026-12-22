using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Schedules.Commands.CreateSchedule;

public class CreateScheduleCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService,
    IScheduleNotifications appointmentNotifications
) : IRequestHandler<CreateScheduleCommand, Result<long>>
{

    public async Task<Result<long>> Handle(CreateScheduleCommand request, CancellationToken ct)
    {
        var persianDate = new PersianDate(request.Date);

        // CRIT-06 / CRIT-07: availability check + insert run atomically. The per-tenant/day lock serializes concurrent
        // bookings so two requests can no longer both pass the overlap check. Disposing the transaction without
        // committing (any early return below) rolls it back and releases the lock.
        var operationId = Guid.NewGuid();
        await using var transaction = await uow.BeginTransactionAsync(ct);
        await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(currentTenantService.CurrentTenant.TenantId), ct);
        var before = await appointmentNotifications.CaptureSchedulesAsync([], ct);
        await uow.AcquireExclusiveLockAsync(
            ScheduleBookingLock.For(currentTenantService.CurrentTenant.TenantId, persianDate.Date), ct);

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
            if (((int)requestEnd.TotalDays) > 0)
            {
                return Result<long>.Invalid("امکان ثبت نوبتی که پایان آن در روز جاری نباشد، وجود ندارد");
            }
            var isReserved = await uow.Schedules.IsSlotTakenAsync(persianDate.Date, requestStart, requestEnd, request.HallId, ct)
                || await uow.IsSlotHeldAsync(persianDate.Date, requestStart, requestEnd, request.HallId, ct);
            if (isReserved)
            {
                return Result<long>.Conflict("این تاریخ و ساعت برای خانواده دیگری رزرو شده است");
            }

            var hasScheduleInThisTime = await uow.Schedules.FamilyHasOverlapAsync(persianDate.Date, requestStart, requestEnd, request.FamilyId, ct);

            if (hasScheduleInThisTime)
            {
                return Result<long>.Conflict("برای این خانواده در این بازه زمانی، نوبت دیگری ثبت شده!");

            }

            // APP-201: shared working-time rule (shift, or tenant work hours when no shift is configured).
            var workingTime = await ScheduleAvailability.ValidateWorkingTimeAsync(
                uow, currentTenantService.CurrentTenant.TenantId, request.HallId,
                persianDate.MiladiDate.HasValue ? persianDate.MiladiDateOnly : null,
                requestStart, requestEnd, request.Duration, ct);
            if (!workingTime.Success)
            {
                return workingTime.Failed<long>();
            }
        }

        if (request.BookingMethodId is { } bookingMethodId
            && !await ScheduleBookingMethod.IsSelectableAsync(uow, bookingMethodId, ct))
        {
            return Result<long>.Invalid(ScheduleBookingMethod.InvalidMessage);
        }

        if (request.ReservationPersonnelId is { } reservationId
            && !await ExecutionAssignments.IsSelectableReservationAsync(uow, reservationId, ct))
        {
            return Result<long>.Invalid(ExecutionAssignments.InvalidReservationMessage);
        }

        long? locationId = null;
        if (request.HallId.HasValue)
        {
            locationId = await uow.Items
                .Where(x => x.Id == request.HallId)
                .Select(x => x.ParentId)
                .SingleAsync(ct);
        }

        var schedule = new Schedule
        {
            Date = persianDate.Date,
            MiladiDate = persianDate.MiladiDate.Value,
            Description = request.Desc,
            Duration = request.Duration,
            FamilyId = request.FamilyId,
            LocationId = locationId,
            HallId = request.HallId,
            PhotoTopicId = request.PhotoTopicId.Value,
            BookingMethodId = request.BookingMethodId,
            MinimumPhotoCount = request.MinimumPhotoCount,
            ReservationPersonnelId = request.ReservationPersonnelId,
            Time = time,
            ProjectId = request.ProjectId,
            // Settings.aspx "deposit required to book": enforced here, the modal checkbox is only UX.
            RequiredGetDeposit = request.RequiredGetDeposit
                || await Studio.Application.Features.Settings.StudioSettings.StudioSettingsStore.RequireDepositToBookAsync(
                    uow, currentTenantService.CurrentTenant.TenantId, ct)
        };
        uow.Schedules.Add(schedule);

        // Sync ProjectTime if ProjectId is provided
        if (schedule.ProjectId.HasValue)
        {
            var projectTime = new ProjectTime
            {
                TenantId = currentTenantService.CurrentTenant.TenantId,
                ProjectId = schedule.ProjectId.Value,
                Schedule = schedule, // navigation: schedule.Id is not generated yet (was ScheduleId = 0)
                Date = schedule.Date,
                Time = schedule.Time,
                LocationId = schedule.LocationId ?? 0,
                HallId = schedule.HallId ?? 0,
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
        }

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            return result.Failed<long>();
        }

        if (schedule.ProjectId.HasValue)
            await ExecutionAssignments.RefreshReservationAsync(uow, currentTenantService.CurrentTenant.TenantId,
                schedule.Id, schedule.ReservationPersonnelId, ct);

        var after = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], ct);
        await appointmentNotifications.StageAsync(before, after, operationId, ct);
        result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return result.Failed<long>();
        await transaction.CommitAsync(ct);

        return Result<long>.Ok(schedule.Id);
    }
}

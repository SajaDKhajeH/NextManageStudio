using Studio.Application.Common.Interfaces;
using Studio.Application.Features.NotificationTemplates;
using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.UpdateSchedule;

internal sealed class UpdateScheduleCommandHandler(
    IDomainEventDispatcher domainEventDispatcher,
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow)
: IRequestHandler<UpdateScheduleCommand, Result<long>>
{

    public async Task<Result<long>> Handle(UpdateScheduleCommand request, CancellationToken ct)
    {
        var persianDate = new PersianDate(request.Date);

        // CRIT-06 / CRIT-07: same booking lock as CreateSchedule for the target day; early returns roll back.
        await using var transaction = await uow.BeginTransactionAsync(ct);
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
        bool isScheduleTimeChanged = false;
        if (schedule.Date != persianDate.Date)
        {
            schedule.Date = persianDate.Date;
            isScheduleTimeChanged = true;
        }
        schedule.MiladiDate = persianDate.MiladiDate.Value;
        schedule.Description = request.Desc;
        schedule.Duration = request.Duration;
        schedule.FamilyId = request.FamilyId;
        schedule.RequiredGetDeposit = request.RequiredGetDeposit;
        // The hall is kept (see above).
        schedule.PhotoTopicId = request.PhotoTopicId.Value;
        if (schedule.Time?.ToTime() != time?.ToTime())
        {
            schedule.Time = time;
            isScheduleTimeChanged = true;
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

        // APP-202: the reminder moves with the schedule, in the same transaction and SaveChanges (was: changed after
        // the commit and never saved, with the sign flipped so it fired AFTER the session; schedules without a
        // reminder never got one).
        if (isScheduleTimeChanged && !schedule.IsCanceled)
        {
            var d = persianDate.MiladiDate.Value;
            var t = time ?? new TimeSpan(09, 00, 00);
            var scheduleTime = new DateTime(d.Year, d.Month, d.Day, t.Hours, t.Minutes, t.Seconds);

            var projectTypeIds = await uow.GetProjectTypeIdsAsync(request.Id, null, ct);
            var notificationTemplate = await uow.ResolveNotificationTemplateAsync(NotificationTemplateKeys.ScheduleReminder, projectTypeIds, onlyActive: true, ct);
            if (notificationTemplate != null)
            {
                var reminderNotif = await uow.NotificationSchedules
                    .Where(x => x.EntityName == nameof(Schedule) && x.EntityId == request.Id)
                    .FirstOrDefaultAsync(ct);
                if (reminderNotif != null)
                {
                    reminderNotif.Reschedule(scheduleTime, notificationTemplate.SendHoursToEvent);
                }
                else
                {
                    uow.NotificationSchedules.Add(new NotificationSchedule(
                        nameof(Schedule), schedule.Id,
                        NotificationSchedule.ReminderTime(scheduleTime, notificationTemplate.SendHoursToEvent),
                        notificationTemplate.Id));
                }
            }
        }

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return result.Failed<long>();

        await transaction.CommitAsync(ct);


        if (isScheduleTimeChanged)
        {
            #region TimeChangeNotify
            var family = await uow.Families
                .Where(x => x.Id == request.FamilyId)
                .Select(x => new
                {
                    x.Title,
                    FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                    MotherMobile = x.Mother == null ? "" : x.Mother.Mobile,
                    x.FatherId,
                    x.MotherId
                }).SingleOrDefaultAsync(ct);
            schedule.AddDomainEvent(new CreateScheduleEvent
            {
                ScheduleId = schedule.Id,
                TopicTitle = schedule.PhotoTopic.Title,
                Date = schedule.Date,
                Time = schedule.Time?.ToTime(),
                FamilyTitle = family.Title,
                FatherMobile = family.FatherMobile,
                MotherMobile = family.MotherMobile,
                MotherId = family.MotherId,
                FatherId = family.FatherId,
                IsTimeChangeEvent = isScheduleTimeChanged
            });

            await domainEventDispatcher.DispatchEventsAsync(schedule.DomainEvents, ct);
            schedule.ClearDomainEvents();
            #endregion
        }

        return Result<long>.Ok(schedule.Id);
    }
}

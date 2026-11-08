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

        TimeSpan? time = null;
        if (TimeSpan.TryParse(request.Time, out _))
        {
            time = TimeSpan.Parse(request.Time);
        }

        if (time.HasValue)
        {
            var requestStart = time.Value;
            var requestEnd = requestStart.Add(TimeSpan.FromMinutes(request.Duration));

            var isReserved = await uow.Schedules.IsSlotTakenAsync(
                persianDate.Date, requestStart, requestEnd, request.HallId, ct, excludeScheduleId: request.Id);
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

            var isShiftValidated = false;

            if (request.HallId.HasValue && persianDate.MiladiDate.HasValue)
            {
                var miladiDateOnly = persianDate.MiladiDateOnly;

                var workDay = await uow.StudioWorkDays
                    .Include(x => x.Shifts)
                    .FirstOrDefaultAsync(x => x.HallId == request.HallId.Value && x.MiladiDate == miladiDateOnly, ct);

                if (workDay != null)
                {
                    if (workDay.IsOff)
                    {
                        return Result<long>.Failed("سالن در این تاریخ تعطیل می‌باشد");
                    }

                    if (workDay.Shifts != null && workDay.Shifts.Any())
                    {
                        var matchedShift = workDay.Shifts.FirstOrDefault(s =>
                            requestStart >= s.StartTime && requestEnd <= s.EndTime);

                        if (matchedShift == null)
                        {
                            return Result<long>.Failed("ساعت انتخابی خارج از بازه شیفت‌های کاری تعریف‌شده برای این سالن است");
                        }

                        if (matchedShift.SlotDuration > 0 && request.Duration % matchedShift.SlotDuration != 0)
                        {
                            return Result<long>.Failed($"مدت زمان انتخابی باید مضربی از {matchedShift.SlotDuration} دقیقه باشد");
                        }

                        isShiftValidated = true;
                    }
                }
            }
            if (isShiftValidated)
            {

                var tenantId = currentTenantService.CurrentTenant.TenantId;

                var settings = await uow.Settings
                    .Where(x => x.TenantId == tenantId &&
                        (x.Key == SettingKeys.WorkStartTime ||
                         x.Key == SettingKeys.WorkEndTime ||
                         x.Key == SettingKeys.SlotIntervalMinutes))
                    .ToDictionaryAsync(x => x.Key, x => x.Value, ct);

                settings.TryGetValue(SettingKeys.WorkStartTime, out var start);
                settings.TryGetValue(SettingKeys.WorkEndTime, out var end);
                settings.TryGetValue(SettingKeys.SlotIntervalMinutes, out var interval);

                if (TimeSpan.TryParse(start, out var workStart) && TimeSpan.TryParse(end, out var workEnd))
                {
                    if (requestStart < workStart || requestEnd > workEnd)
                    {
                        return Result<long>.Failed("ساعت انتخابی خارج از بازه کاری است");
                    }
                }

                if (int.TryParse(interval, out var slotMinutes) && slotMinutes > 0)
                {
                    if (request.Duration % slotMinutes != 0)
                    {
                        return Result<long>.Failed($"مدت زمان نوبت باید مضربی از {slotMinutes} دقیقه باشد");
                    }
                }
            }
        }
        bool isScheduleTimeChanged = false;
        var schedule = await uow.Schedules
            .Include(x => x.PhotoTopic)
            .SingleAsync(x => x.Id == request.Id, ct);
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
        //schedule.HallId = request.HallId;
        schedule.PhotoTopicId = request.PhotoTopicId.Value;
        if (schedule.Time?.ToTime() != time?.ToTime())
        {
            schedule.Time = time;
            isScheduleTimeChanged = true;
        }
        schedule.ProjectId = request.ProjectId;
        uow.Schedules.Update(schedule);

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

                uow.ProjectTimes.Update(existingProjectTime);
            }
            else
            {

                long? locationId = null;
                if (request.HallId.HasValue)
                {
                    locationId = await uow.Items
                        .Where(x => x.Id == request.HallId.Value)
                        .Select(x => x.ParentId)
                        .SingleAsync(ct);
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
                    HallId = request.HallId.Value,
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

        await transaction.CommitAsync(ct);


        if (isScheduleTimeChanged)
        {
            var d = persianDate.MiladiDate.Value;
            var t = time ?? new TimeSpan(09, 00, 00);
            #region Reminder
            var reminderNotif = await uow.NotificationSchedules
                .Where(x => x.EntityName == nameof(Schedule) && x.EntityId == request.Id)
                .SingleOrDefaultAsync(ct);
            if (reminderNotif != null)
            {
                var projectTypeIds = await uow.GetProjectTypeIdsAsync(request.Id, null, ct);
                var notificationTemplate = await uow.ResolveNotificationTemplateAsync(NotificationTemplateKeys.ScheduleReminder, projectTypeIds, onlyActive: true, ct);

                if (notificationTemplate != null)
                {
                    var scheduleTime = new DateTime(d.Year, d.Month, d.Day, t.Hours, t.Minutes, t.Seconds);
                    reminderNotif.SendAt = scheduleTime.AddHours(notificationTemplate.SendHoursToEvent);
                }
            }
            #endregion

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

using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.CreateSchedule;

public class CreateScheduleCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService,
    IDomainEventDispatcher domainEventDispatcher
) : IRequestHandler<CreateScheduleCommand, Result<long>>
{

    public async Task<Result<long>> Handle(CreateScheduleCommand request, CancellationToken ct)
    {
        var persianDate = new PersianDate(request.Date);

        // CRIT-06 / CRIT-07: availability check + insert run atomically. The per-tenant/day lock serializes concurrent
        // bookings so two requests can no longer both pass the overlap check. Disposing the transaction without
        // committing (any early return below) rolls it back and releases the lock.
        await using var transaction = await uow.BeginTransactionAsync(ct);
        await uow.AcquireExclusiveLockAsync(
            ScheduleBookingLock.For(currentTenantService.CurrentTenant.TenantId, persianDate.Date), ct);

        if (request.Time.HasValue)
        {
            var requestStart = request.Time.Value;
            var requestEnd = requestStart.Add(TimeSpan.FromMinutes(request.Duration));

            var isReservedQuery = uow.Schedules
                .Where(x => x.IsCanceled == false)
                .Where(x => x.Date == persianDate.Date)
                .Where(x => x.Time < requestEnd && x.EndTime > requestStart);

            if (request.HallId.HasValue)
            {
                isReservedQuery = isReservedQuery.Where(x => x.HallId == request.HallId);
            }
            var isReserved = await isReservedQuery.AnyAsync(ct);
            if (isReserved)
            {
                return Result<long>.Conflict("این تاریخ و ساعت برای خانواده دیگری رزرو شده است");
            }

            var hasScheduleInThisTime = await uow.Schedules
                .Where(x => x.IsCanceled == false)
                .Where(x => x.Date == persianDate.Date)
                .Where(x => x.Time < requestEnd && x.EndTime > requestStart)
                .Where(x => x.FamilyId == request.FamilyId)
                .AnyAsync(ct);

            if (hasScheduleInThisTime)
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

            if (!isShiftValidated)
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
                        return Result<long>.Failed($"ساعت انتخابی باید مضربی از {slotMinutes} دقیقه باشد");
                    }
                }
            }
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
            Time = request.Time,
            ProjectId = request.ProjectId,
            RequiredGetDeposit = request.RequiredGetDeposit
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



        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            return result.Failed<long>();
        }

        await transaction.CommitAsync(ct);

        // Domain events only after the commit (MAJ-02): handlers never see a rolled-back booking.
        var photoTopicTitle = await uow.Items
            .Where(x => x.Id == request.PhotoTopicId.Value)
            .Select(x => x.Title)
            .SingleOrDefaultAsync(ct);

        schedule.AddDomainEvent(new CreateScheduleEvent
        {
            TopicTitle = photoTopicTitle,
            ScheduleId = schedule.Id,
            Date = schedule.Date,
            Time = schedule.Time?.ToTime(),
            FamilyTitle = family.Title,
            FatherMobile = family.FatherMobile,
            MotherMobile = family.MotherMobile,
            MotherId = family.MotherId,
            FatherId = family.FatherId,
            IsTimeChangeEvent = false,
            IsReserv = schedule.RequiredGetDeposit
        });

        await domainEventDispatcher.DispatchEventsAsync(schedule.DomainEvents, ct);
        schedule.ClearDomainEvents();

        return Result<long>.Ok(schedule.Id);
    }
}

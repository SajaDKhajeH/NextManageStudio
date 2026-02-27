using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.UpdateSchedule;

internal sealed class UpdateScheduleCommandHandler(
    IDomainEventDispatcher domainEventDispatcher,
    IStudioUnitOfWork uow)
: IRequestHandler<UpdateScheduleCommand, Result<long>>
{

    public async Task<Result<long>> Handle(UpdateScheduleCommand request, CancellationToken ct)
    {
        var persianDate = new PersianDate(request.Date);
        if (request.Time.HasValue)
        {
            var isReservedQuery = uow.Schedules
                .Where(x =>
                    x.Id != request.Id &&
                    !x.IsCanceled &&
                    x.Time == request.Time &&
                    x.Date == persianDate.Date);
            if (request.LocationId.HasValue)
            {
                isReservedQuery = isReservedQuery.Where(x => x.LocationId == request.LocationId);
            }
            var isReserved = await isReservedQuery.AnyAsync(ct);
            if (isReserved)
            {
                return Result<long>.Failed("این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است");
            }
        }
        bool isScheduleTimeChanged = false;
        var schedule = await uow.Schedules.SingleAsync(x => x.Id == request.Id, ct);
        if (schedule.Date != persianDate.Date)
        {
            schedule.Date = persianDate.Date;
            isScheduleTimeChanged = true;
        }
        schedule.MiladiDate = persianDate.MiladiDate.Value;
        schedule.Description = request.Desc;
        schedule.Duration = request.Duration;
        schedule.FamilyId = request.FamilyId;
        schedule.LocationId = request.LocationId;
        schedule.PhotoTopicId = request.PhotoTopicId.Value;
        if (schedule.Time?.ToTime() != request.Time?.ToTime())
        {
            schedule.Time = request.Time;
            isScheduleTimeChanged = true;
        }
        schedule.ProjectId = request.ProjectId;
        uow.Schedules.Update(schedule);
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result<long>.Failed(result.Message);



        if (isScheduleTimeChanged)
        {
            var d = persianDate.MiladiDate.Value;
            var t = request.Time ?? new TimeSpan(09, 00, 00);
            #region Reminder
            var reminderNotif = await uow.NotificationSchedules
                .Where(x => x.EntityName == nameof(Schedule) && x.EntityId == request.Id)
                .SingleOrDefaultAsync(ct);
            if (reminderNotif != null)
            {
                var notificationTemplate = await uow.NotificationTemplates
                    .Where(x => x.Key == NotificationTemplateKeys.ScheduleReminder && x.Active)
                    .SingleOrDefaultAsync(ct);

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

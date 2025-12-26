using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Schedules.Commands.UpdateSchedule;

public class UpdateScheduleCommandHandler(IStudioUnitOfWork uow)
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
        var schedule = await uow.Schedules.SingleAsync(x => x.Id == request.Id, ct);
        schedule.Date = persianDate.Date;
        schedule.MiladiDate = persianDate.MiladiDate.Value;
        schedule.Description = request.Desc;
        schedule.Duration = request.Duration;
        schedule.FamilyId = request.FamilyId;
        schedule.LocationId = request.LocationId;
        schedule.PhotoTopicId = request.PhotoTopicId.Value;
        schedule.Time = request.Time;
        schedule.ProjectId = request.ProjectId;
        uow.Schedules.Update(schedule);
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result<long>.Failed(result.Message);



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
                var d = persianDate.MiladiDate.Value;
                var t = request.Time ?? new TimeSpan(09, 00, 00);
                var scheduleTime = new DateTime(d.Year, d.Month, d.Day, t.Hours, t.Minutes, t.Seconds);
                reminderNotif.SendAt = scheduleTime.AddHours(notificationTemplate.SendHoursToEvent);
            }
        }

        return Result<long>.Ok(schedule.Id);
    }
}

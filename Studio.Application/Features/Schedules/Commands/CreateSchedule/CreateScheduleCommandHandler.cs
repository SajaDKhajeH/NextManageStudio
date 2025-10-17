using MediatR;
using Studio.Application.Features.Notification.Queries.GetNotifications;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Schedules.Commands.CreateSchedule;

public class CreateScheduleCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<CreateScheduleCommand, Result<long>>
{

    public async Task<Result<long>> Handle(CreateScheduleCommand request, CancellationToken ct)
    {
        var persianDate = new PersianDate(request.Date);
        if (request.Time.HasValue)
        {
            var isReservedQuery = uow.Schedules
                .Where(x => x.Time == request.Time && x.Date == persianDate.Date);
            if (request.LocationId.HasValue)
            {
                isReservedQuery = isReservedQuery.Where(x => x.LocationId == request.LocationId);
            }
            var isReserved = await isReservedQuery.AnyAsync();
            if (isReserved)
            {
                return Result<long>.Failed("این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است");
            }
        }

        var schedule = new Schedule
        {
            Date = persianDate.Date,
            MiladiDate = persianDate.MiladiDate.Value,
            Description = request.Desc,
            Duration = request.Duration,
            FamilyId = request.FamilyId,
            LocationId = request.LocationId,
            PhotoTopicId = request.PhotoTopicId.Value,
            Time = request.Time,
            ProjectId = request.ProjectId
        };
        uow.Schedules.Add(schedule);
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result<long>.Failed(result.Message);

        var notif = await GetNotificationScheduleAsync(schedule, ct);
        if (notif != null)
        {
            uow.NotificationSchedules.Add(notif);
            result = await uow.SaveChangesAsync(ct);
            #region Dont return failed if not success
            //if (!result.Success)
            //    return Result<long>.Failed(result.Message);
            #endregion
        }

        return Result<long>.Ok(schedule.Id);
    }

    private async Task<NotificationSchedule> GetNotificationScheduleAsync(Schedule schedule, CancellationToken ct)
    {
        var notificationTemplate = await uow.NotificationTemplates
              .Where(x => x.Key == NotificationTemplateKeys.ScheduleReminder && x.Active)
              .SingleOrDefaultAsync(ct);

        if (notificationTemplate == null)
        {
            return null;
        }
        var d = schedule.MiladiDate;
        var t = schedule.Time ?? new TimeSpan(09, 00, 00);
        var scheduleTime = new DateTimeOffset(d.Year, d.Month, d.Day, t.Hours, t.Minutes, t.Seconds, DateTimeOffset.UtcNow.Offset);

        return new NotificationSchedule
            (
                nameof(Schedule),
                schedule.Id,
                scheduleTime.AddHours(notificationTemplate.SendHoursToEvent)
            );
    }
}

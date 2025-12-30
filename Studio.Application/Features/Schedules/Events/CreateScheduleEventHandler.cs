using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Events;

internal sealed class CreateScheduleEventHandler : INotificationHandler<CreateScheduleEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;
    private readonly ICurrentTenantService _currentTenantService;

    public CreateScheduleEventHandler(
        ISmsSender smsSender,
        IStudioUnitOfWork uow,
        ICurrentTenantService currentTenantService)
    {
        _smsSender = smsSender;
        _uow = uow;
        _currentTenantService = currentTenantService;
    }

    public async Task Handle(CreateScheduleEvent notification, CancellationToken ct)
    {
        if (notification.IsTimeChangeEvent)
        {
            #region Schedule time change
            var timeChangedNotify = await _uow.NotificationTemplates
                .Where(x => x.Key == ScheduleReminder.ScheduleTimeChangedKey)
                .SingleOrDefaultAsync(ct);

            if (!(timeChangedNotify?.Active ?? false))
            {
                string text = ScheduleNotify.GenerateText(
                    timeChangedNotify.TemplateText,
                    notification.FamilyTitle,
                    notification.Date,
                    notification.Time
                );

                if (timeChangedNotify.SendSms)
                {
                    if (timeChangedNotify.SendToFather && notification.FatherId.HasValue && notification.FatherMobile.IsValidMobile())
                        await SendSmsAsync(notification.FatherMobile, notification.FatherId.Value, text, ct);

                    if (timeChangedNotify.SendToMother && notification.MotherId.HasValue && notification.MotherMobile.IsValidMobile())
                        await SendSmsAsync(notification.MotherMobile, notification.MotherId.Value, text, ct);
                }
            }
            #endregion
        }
        else
        {
            #region Insert schedule
            var reminder = await GetNotificationScheduleAsync(notification, ct);
            if (reminder != null)
            {
                _uow.NotificationSchedules.Add(reminder);
                await _uow.SaveChangesAsync(ct);
            }

            var afterReservSchedule = await _uow.NotificationTemplates
                .Where(x => x.Key == ScheduleNotify.AfterReservScheduleKey)
                .SingleAsync(ct);

            if (!afterReservSchedule.Active)
            {
                return;
            }

            string text = ScheduleNotify.GenerateText(
                afterReservSchedule.TemplateText,
                notification.FamilyTitle,
                notification.Date,
                notification.Time
            );

            if (afterReservSchedule.SendSms)
            {
                if (afterReservSchedule.SendToFather && notification.FatherId.HasValue && notification.FatherMobile.IsValidMobile())
                    await SendSmsAsync(notification.FatherMobile, notification.FatherId.Value, text, ct);

                if (afterReservSchedule.SendToMother && notification.MotherId.HasValue && notification.MotherMobile.IsValidMobile())
                    await SendSmsAsync(notification.MotherMobile, notification.MotherId.Value, text, ct);
            }
            #endregion
        }

    }
    private async Task<NotificationSchedule> GetNotificationScheduleAsync(CreateScheduleEvent schedule, CancellationToken ct)
    {
        var notificationTemplate = await _uow.NotificationTemplates
              .Where(x => x.Key == NotificationTemplateKeys.ScheduleReminder && x.Active)
              .SingleOrDefaultAsync(ct);

        if (notificationTemplate == null)
        {
            return null;
        }
        var d = schedule.Date.ToMiladi();
        var t = TimeSpan.Parse(schedule.Time ?? "09:00");
        var scheduleTime = new DateTime(d.Year, d.Month, d.Day, t.Hours, t.Minutes, t.Seconds);

        return new NotificationSchedule
            (
                nameof(Schedule),
                schedule.ScheduleId,
                scheduleTime.AddHours(notificationTemplate.SendHoursToEvent * -1),
                notificationTemplate.Id
            );
    }
    private async Task SendSmsAsync(string mobile, long personId, string text, CancellationToken ct)
    {
        var notif = new Domain.Entities.Notification
        {
            Text = text,
            Mobile = mobile,
            IsSms = true,
            SendAt = DateTime.Now,
            PersonId = personId,
            TenantId = _currentTenantService.CurrentTenant.TenantId,
        };
        _uow.Notifications.Add(notif);

        var notifSaveRes = await _uow.SaveChangesAsync(ct);
        if (notifSaveRes.Success)
        {
            var sendSMSRes = await _smsSender.SendSmsAsync(notif.TenantId, mobile, text, ct);
            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notif.SentTime = DateTime.Now;
                notif.SuccessId = data.MessageId;
                notif.Cost = data.Cost;
            }
            else
            {
                notif.FailedTime = DateTime.Now;
                notif.FailedText = sendSMSRes.Message;
            }
            await _uow.SaveChangesAsync(ct);
        }
    }
}
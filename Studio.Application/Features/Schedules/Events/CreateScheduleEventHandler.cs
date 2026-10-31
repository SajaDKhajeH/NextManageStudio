using Studio.Application.Common.Interfaces;
using Studio.Application.Features.NotificationTemplates;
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
        var projectTypeIds = await _uow.GetProjectTypeIdsAsync(notification.ScheduleId, null, ct);

        if (notification.IsTimeChangeEvent)
        {
            #region Schedule time change
            var timeChangedNotify = await _uow.NotificationTemplates
                .ResolveAsync(ScheduleReminder.ScheduleTimeChangedKey, projectTypeIds, onlyActive: false, ct);

            if (timeChangedNotify?.Active ?? false)
            {
                string text = ScheduleNotify.GenerateTextForReserv(
                    timeChangedNotify.TemplateText,
                    notification.TopicTitle,
                    notification.FamilyTitle,
                    notification.Date,
                    notification.Time
                );

                if (timeChangedNotify.SendSms)
                {
                    if (timeChangedNotify.SendToFather && notification.FatherId.HasValue && notification.FatherMobile.IsValidMobile())
                    {
                        await SendSmsAsync(
                            notification.FatherMobile,
                            notification.FatherId.Value,
                            text,
                            timeChangedNotify.Id,
                            notification.ScheduleId,
                            ct);
                    }

                    if (timeChangedNotify.SendToMother && notification.MotherId.HasValue && notification.MotherMobile.IsValidMobile())
                    {
                        await SendSmsAsync(
                            notification.MotherMobile,
                            notification.MotherId.Value,
                            text,
                            timeChangedNotify.Id,
                            notification.ScheduleId,
                            ct);
                    }
                }
            }
            #endregion
        }
        else
        {
            #region Insert schedule
            if(notification.IsReserv)
            {
                var afterReservSchedule = await _uow.NotificationTemplates
                .ResolveAsync(ScheduleNotify.AfterReservScheduleKey, projectTypeIds, onlyActive: false, ct);

                if (afterReservSchedule == null || !afterReservSchedule.Active)
                {
                    return;
                }

                string text = ScheduleNotify.GenerateTextForReserv(
                    afterReservSchedule.TemplateText,
                    notification.TopicTitle,
                    notification.FamilyTitle,
                    notification.Date,
                    notification.Time
                );

                if (afterReservSchedule.SendSms)
                {
                    if (afterReservSchedule.SendToFather && notification.FatherId.HasValue && notification.FatherMobile.IsValidMobile())
                    {
                        await SendSmsAsync(
                            notification.FatherMobile,
                            notification.FatherId.Value,
                            text,
                            afterReservSchedule.Id,
                            notification.ScheduleId,
                            ct);
                    }

                    if (afterReservSchedule.SendToMother && notification.MotherId.HasValue && notification.MotherMobile.IsValidMobile())
                    {
                        await SendSmsAsync(
                            notification.MotherMobile,
                            notification.MotherId.Value,
                            text,
                            afterReservSchedule.Id,
                            notification.ScheduleId,
                            ct);
                    }
                }
            }
            else
            {
                var reminder = await GetNotificationScheduleAsync(notification, projectTypeIds, ct);
                if (reminder != null)
                {
                    _uow.NotificationSchedules.Add(reminder);
                    await _uow.SaveChangesAsync(ct);
                }
            }
            #endregion
        }

    }
    private async Task<NotificationSchedule> GetNotificationScheduleAsync(
        CreateScheduleEvent schedule,
        IReadOnlyCollection<long> projectTypeIds,
        CancellationToken ct)
    {
        var notificationTemplate = await _uow.NotificationTemplates
              .ResolveAsync(NotificationTemplateKeys.ScheduleReminder, projectTypeIds, onlyActive: true, ct);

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
    private async Task SendSmsAsync(string mobile,
        long personId,
        string text,
        long templateId,
        long scheduleId,
        CancellationToken ct)
    {
        var notif = Domain.Entities.Notification.ForCancelSchedule
        (
            tenantId: _currentTenantService.CurrentTenant.TenantId,
            mobile: mobile,
            text: text,
            personId: personId,
            scheduleId: scheduleId,
            templateId: templateId
        );
        _uow.Notifications.Add(notif);

        var notifSaveRes = await _uow.SaveChangesAsync(ct);
        if (notifSaveRes.Success)
        {
            var sendSMSRes = await _smsSender.SendSmsAsync(notif.TenantId, mobile, text, ct);
            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notif.SetSuccess(data.MessageId, data.Cost);
            }
            else
            {
                notif.SetFailed(sendSMSRes.Message);
            }
            await _uow.SaveChangesAsync(ct);
        }
    }
}
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Schedules.Events;

internal class CancelScheduleEventHandler : INotificationHandler<CancelScheduleEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;
    private readonly ICurrentTenantService _currentTenantService;

    public CancelScheduleEventHandler(ISmsSender smsSender, IStudioUnitOfWork uow, ICurrentTenantService currentTenantService)
    {
        _smsSender = smsSender;
        _uow = uow;
        _currentTenantService = currentTenantService;
    }

    public async Task Handle(CancelScheduleEvent notification, CancellationToken ct)
    {
        if (notification.CancelReasonId == null)
            return;

        var reminderNotif = await _uow.NotificationSchedules
            .Where(x => x.EntityName == nameof(Schedule) && x.EntityId == notification.ScheduleId)
            .SingleOrDefaultAsync(ct);

        if (reminderNotif != null)
        {
            _uow.NotificationSchedules.Remove(reminderNotif);
            await _uow.SaveChangesAsync(ct);
        }

        var scheduleCancelReasonNotif = await _uow.Items
            .Include(x => x.NotificationTemplate)
            .Include(x => x.NotificationTemplate.Users)
            .Where(x => x.Id == notification.CancelReasonId)
            .Select(x => new { x.NotificationTemplate, x.Title })
            .SingleAsync(ct);

        if (!scheduleCancelReasonNotif.NotificationTemplate.Active)
        {
            return;
        }

        var templateText = scheduleCancelReasonNotif.NotificationTemplate.TemplateText;
        var familyTitle = notification.FamilyTitle;
        var date = notification.Date;
        var time = notification.Time;
        var cancelReason = scheduleCancelReasonNotif.Title;
        var text = ScheduleNotify.GenerateTextForCancel(templateText,
        familyTitle,
        date,
        time,
        cancelReason);

        if (scheduleCancelReasonNotif.NotificationTemplate.SendSms)
        {
            foreach (var user in scheduleCancelReasonNotif.NotificationTemplate.Users)
            {
                await SendSmsAsync(
                    mobile: user.Mobile,
                    personId: user.Id,
                    scheduleId: notification.ScheduleId,
                    templateId: scheduleCancelReasonNotif.NotificationTemplate.Id,
                    text,
                    ct);
            }
        }
    }
    private async Task SendSmsAsync(
        string mobile,
        long personId,
        long scheduleId,
        long templateId,
        string text,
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

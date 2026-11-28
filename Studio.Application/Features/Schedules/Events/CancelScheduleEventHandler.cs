using Studio.Application.Common.Interfaces;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Schedules.Events;

internal class CancelScheduleEventHandler(
    ISmsSender smsSender,
    IStudioUnitOfWork uow, 
    ICurrentTenantService currentTenantService
    ) : INotificationHandler<CancelScheduleEvent>
{
    public async Task Handle(CancelScheduleEvent notification, CancellationToken ct)
    {
        if (notification.CancelReasonId == null)
            return;

        var scheduleCancelReasonNotif = await uow.Items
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
            tenantId: currentTenantService.CurrentTenant.TenantId,
            mobile: mobile,
            text: text,
            personId: personId,
            scheduleId: scheduleId,
            templateId: templateId
        );
        uow.Notifications.Add(notif);

        var notifSaveRes = await uow.SaveChangesAsync(ct);
        if (notifSaveRes.Success)
        {
            var sendSMSRes = await smsSender.SendSmsAsync(notif.TenantId, mobile, text, ct);
            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notif.SetSuccess(data.MessageId, data.Cost);
            }
            else
            {
                notif.SetFailed(sendSMSRes.Message);
            }
            await uow.SaveChangesAsync(ct);
        }
    }
}

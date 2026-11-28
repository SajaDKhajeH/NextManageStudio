using Studio.Application.Common.Interfaces;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Events;

internal class CancelScheduleEventHandler(
    ISmsSender smsSender,
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService
    ) : INotificationHandler<CancelScheduleEvent>
{
    public async Task Handle(CancelScheduleEvent notification, CancellationToken ct)
    {
        if (notification.PhotoTopicId == null)
            return;

        var scheduleCancelNotif = await uow.NotificationTemplates
            .AsNoTracking()
            .Where(nt => nt.Key == ScheduleNotify.CancelScheduleReasonKey && nt.Active)
            .Select(nt => new
            {
                nt.Id,
                nt.Active,
                nt.TemplateText,
                nt.SendSms,
                nt.SendToMother,
                nt.SendToFather,
                Users = nt.Users.Select(u => new { u.Id, u.Mobile }).ToList()
            }).FirstOrDefaultAsync(ct);

        if (scheduleCancelNotif is null || !scheduleCancelNotif.Active)
        {
            return;
        }

        var templateText = scheduleCancelNotif.TemplateText;
        var familyTitle = notification.FamilyTitle;
        var date = notification.Date;
        var time = notification.Time;
        var cancelReason = notification.CancelReasonTitle;
        var text = ScheduleNotify.GenerateTextForCancel(templateText,
        familyTitle,
        date,
        time,
        cancelReason);

        if (scheduleCancelNotif.SendSms)
        {
            foreach (var user in scheduleCancelNotif.Users)
            {
                await SendSmsAsync(
                    mobile: user.Mobile,
                    personId: user.Id,
                    scheduleId: notification.ScheduleId,
                    templateId: scheduleCancelNotif.Id,
                    text,
                    ct);
            }

            if (scheduleCancelNotif.SendToMother && notification.MotherId.HasValue && notification.MotherMobile.IsValidMobile())
            {
                await SendSmsAsync(
                    mobile: notification.MotherMobile,
                    personId: notification.MotherId.Value,
                    scheduleId: notification.ScheduleId,
                    templateId: scheduleCancelNotif.Id,
                    text,
                    ct);
            }
            if (scheduleCancelNotif.SendToFather && notification.FatherId.HasValue && notification.FatherMobile.IsValidMobile())
            {
                await SendSmsAsync(
                    mobile: notification.FatherMobile,
                    personId: notification.FatherId.Value,
                    scheduleId: notification.ScheduleId,
                    templateId: scheduleCancelNotif.Id,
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

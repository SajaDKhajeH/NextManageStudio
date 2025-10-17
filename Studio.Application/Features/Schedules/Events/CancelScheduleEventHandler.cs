using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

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

        string templateText = scheduleCancelReasonNotif.NotificationTemplate.TemplateText;
        string familyTitle = notification.FamilyTitle;
        string date = notification.Date;
        string time = notification.Time;
        string cancelReason = scheduleCancelReasonNotif.Title;
        string text = Domain.NotifyHelper.ScheduleNotify.GenerateText(templateText,
        familyTitle,
        date,
        time,
        cancelReason);

        if (scheduleCancelReasonNotif.NotificationTemplate.SendSms)
        {
            foreach (var user in scheduleCancelReasonNotif.NotificationTemplate.Users)
            {
                await SendSmsAsync(user.Mobile, user.Id, text, ct);
            }
        }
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
            var sendSMSRes = await _smsSender.SendSmsAsync(mobile, text, ct);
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

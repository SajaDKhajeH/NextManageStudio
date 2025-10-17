using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Schedules.Events;

internal class CancelScheduleEventHandler : INotificationHandler<CancelScheduleEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;

    public CancelScheduleEventHandler(ISmsSender smsSender, IStudioUnitOfWork uow)
    {
        _smsSender = smsSender;
        _uow = uow;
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
        string text = Domain.NotifyHelper.CancelSchedule.GenerateText(templateText,
        familyTitle,
        date,
        time,
        cancelReason);

        if (scheduleCancelReasonNotif.NotificationTemplate.SendSms)
        {
            foreach (var user in scheduleCancelReasonNotif.NotificationTemplate.Users)
            {
                await _smsSender.SendSmsAsync(user.Mobile, text, ct);
            }
        }
    }
}

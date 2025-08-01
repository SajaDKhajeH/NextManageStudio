using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Schedules.Events;

internal class CancelScheduleEventHandler : INotificationHandler<CancelScheduleEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;
    //private readonly IEmailSender _emailSender;

    public CancelScheduleEventHandler(ISmsSender smsSender, IStudioUnitOfWork uow)
    {
        _smsSender = smsSender;
        _uow = uow;
        // _emailSender = emailSender;
    }

    public async Task Handle(CancelScheduleEvent notification, CancellationToken cancellationToken)
    {
        if (notification.CancelReasonId == null)
            return;

        var scheduleCancelReasonNotif = await _uow.Items
            .Include(x => x.NotificationTemplate)
            .Include(x => x.NotificationTemplate.Users)
            .Where(x => x.Id == notification.CancelReasonId)
            .Select(x => new { x.NotificationTemplate, x.Title })
            .SingleAsync(cancellationToken);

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
                await _smsSender.SendSmsAsync(user.Mobile, text);
            }
        }
    }
}

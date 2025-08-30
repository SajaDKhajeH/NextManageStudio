using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Projects.Events;

internal class FailedProjectEventHandler : INotificationHandler<FailedProjectEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;
    //private readonly IEmailSender _emailSender;

    public FailedProjectEventHandler(ISmsSender smsSender, IStudioUnitOfWork uow)
    {
        _smsSender = smsSender;
        _uow = uow;
        // _emailSender = emailSender;
    }

    public async Task Handle(FailedProjectEvent notification, CancellationToken cancellationToken)
    {
        if (notification.FailedReasonId == null)
            return;

        var failedProjectNotif = await _uow.Items
            .Include(x => x.NotificationTemplate)
            .Include(x => x.NotificationTemplate.Users)
            .Where(x => x.Id == notification.FailedReasonId)
            .Select(x => new { x.NotificationTemplate, x.Title })
            .SingleAsync(cancellationToken);

        if (!failedProjectNotif.NotificationTemplate.Active)
        {
            return;
        }

        string templateText = failedProjectNotif.NotificationTemplate.TemplateText;
        string familyTitle = notification.FamilyTitle;
        string failedReason = failedProjectNotif.Title;
        string text = Domain.NotifyHelper.FailedProject.GenerateText(templateText,
        familyTitle,
        failedReason);

        if (failedProjectNotif.NotificationTemplate.SendSms)
        {
            foreach (var user in failedProjectNotif.NotificationTemplate.Users)
            {
                await _smsSender.SendSmsAsync(user.Mobile, text, cancellationToken);
            }
        }
    }
}

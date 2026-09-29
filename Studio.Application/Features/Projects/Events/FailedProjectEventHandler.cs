using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Invoices;

namespace Studio.Application.Features.Projects.Events;

internal class FailedProjectEventHandler : INotificationHandler<FailedProjectEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;
    private readonly ICurrentTenantService _currentTenantService;
    //private readonly IEmailSender _emailSender;

    public FailedProjectEventHandler(ISmsSender smsSender, IStudioUnitOfWork uow, ICurrentTenantService currentTenantService)
    {
        _smsSender = smsSender;
        _uow = uow;
        _currentTenantService = currentTenantService;
        // _emailSender = emailSender;
    }

    public async Task Handle(FailedProjectEvent notification, CancellationToken ct)
    {
        if (notification.FailedReasonId == null)
            return;

        var failedProjectNotif = await _uow.Items
            .Include(x => x.NotificationTemplate)
            .Include(x => x.NotificationTemplate.Users)
            .Where(x => x.Id == notification.FailedReasonId)
            .Select(x => new { x.NotificationTemplate, x.Title })
            .SingleAsync(ct);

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
                await SendSmsAsync(
                    user.Mobile,
                    user.Id,
                    text,
                    failedProjectNotif.NotificationTemplate.Id,
                    notification.ProjectId,
                    ct);
            }
        }
    }
    private async Task SendSmsAsync(
        string mobile,
        long personId,
        string text,
        long templateId,
        long projectId,
        CancellationToken ct)
    {
        var notif = Domain.Entities.Notification.ForProject
        (
            tenantId: _currentTenantService.CurrentTenant.TenantId,
            mobile: mobile,
            text: text,
            personId: personId,
            templateId: templateId,
            projectId: projectId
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

using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;
using NotificationEntity = Studio.Domain.Entities.Notification;

namespace Studio.Application.Features.Projects.Events;

/// <summary>
/// "Project finished unsuccessfully" SMS to the staff users configured on the failure reason's template.
/// Runs after the command committed (dispatcher logs failures), so it must never throw for a missing configuration.
/// </summary>
internal sealed class FailedProjectEventHandler(
    ISmsSender smsSender,
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService,
    ILogger<FailedProjectEventHandler> logger
) : INotificationHandler<FailedProjectEvent>
{
    public async Task Handle(FailedProjectEvent notification, CancellationToken ct)
    {
        if (notification.FailedReasonId == null)
            return;

        // Explicit projection: Include() is ignored inside a Select, so Users were never loaded this way.
        var reason = await uow.Items.AsNoTracking()
            .Where(x => x.Id == notification.FailedReasonId && x.NotificationTemplate != null)
            .Select(x => new
            {
                ReasonTitle = x.Title,
                TemplateId = x.NotificationTemplate.Id,
                x.NotificationTemplate.TemplateText,
                x.NotificationTemplate.Active,
                x.NotificationTemplate.SendSms,
                x.NotificationTemplate.Deleted,
                Users = x.NotificationTemplate.Users
                    .Where(u => u.Active && !u.Deleted)
                    .Select(u => new { u.Id, u.Mobile })
                    .ToList()
            }).SingleOrDefaultAsync(ct);

        if (reason is not { Active: true, SendSms: true, Deleted: false } || string.IsNullOrWhiteSpace(reason.TemplateText))
            return;

        var text = FailedProject.GenerateText(reason.TemplateText, notification.FamilyTitle, reason.ReasonTitle);
        var tenantId = currentTenantService.CurrentTenant.TenantId;
        foreach (var user in reason.Users.Where(x => x.Mobile.IsValidMobile()).DistinctBy(x => x.Id))
        {
            // One user's gateway failure must not stop the others.
            try
            {
                await SendAsync(tenantId, user.Mobile, user.Id, text, reason.TemplateId, notification.ProjectId, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Failed-project SMS to user {UserId} for project {ProjectId} was not sent",
                    user.Id, notification.ProjectId);
            }
        }
    }

    /// <summary>Log first (durable record), then send, then store the gateway result.</summary>
    private async Task SendAsync(int tenantId, string mobile, long personId, string text, long templateId, long projectId,
        CancellationToken ct)
    {
        var notif = NotificationEntity.ForProject(
            tenantId: tenantId,
            mobile: mobile,
            text: text,
            personId: personId,
            templateId: templateId,
            projectId: projectId);
        uow.Notifications.Add(notif);

        var logged = await uow.SaveChangesAsync(ct);
        if (!logged.Success)
        {
            logger.LogWarning("Failed-project SMS log for user {UserId} was not saved; SMS skipped", personId);
            return;
        }

        var sent = await smsSender.SendSmsAsync(tenantId, mobile, text, ct);
        if (sent.Success)
            notif.SetSuccess(sent.Data.MessageId, sent.Data.Cost);
        else
            notif.SetFailed(sent.Message);
        await uow.SaveChangesAsync(CancellationToken.None); // the SMS is out; always record its result
    }
}

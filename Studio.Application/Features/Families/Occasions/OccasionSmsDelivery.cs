using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Enums;
using NotificationEntity = Studio.Domain.Entities.Notification;

namespace Studio.Application.Features.Families.Occasions;

/// <summary>Sends the occasion greetings of every active studio; called hourly by <c>BirthdaySmsSenderWorker</c>.</summary>
public sealed class OccasionSmsDelivery(IStudioUnitOfWork uow, OccasionSmsPlanner planner, INotificationTemplateRenderer renderer, ISmsSender smsSender)
{
    /// <summary>Sends what is due today and not sent yet. Returns the number of new messages.</summary>
    public async Task<int> SendDueAsync(DateTime today, CancellationToken ct)
    {
        var templates = await uow.NotificationTemplates
           .IgnoreQueryFilters()
           .Join(uow.Tenants, n => n.TenantId, t => t.Id, (n, t) => new { N = n, T = t })
           .Where(x => x.T.Active && x.N.Active && x.N.SendSms && x.N.Deleted == false &&
                    (
                        (x.N.Key == NotificationTemplateKeys.FatherBirthDate && x.N.SendToFather)
                        ||
                        (x.N.Key == NotificationTemplateKeys.MotherBirthDate && x.N.SendToMother)
                        ||
                        ((x.N.Key == NotificationTemplateKeys.WeddingAnniversary || NotificationTemplateKeys.Mahgard.All.Contains(x.N.Key))
                            && (x.N.SendToMother || x.N.SendToFather))
                    )
            )
           .Select(x => new OccasionTemplate(x.N.Id, x.N.TenantId, x.N.Key, x.N.TemplateText, x.N.SendToFather,
               x.N.SendToMother, x.N.SendDaysToEvent))
           .ToListAsync(ct);
        int totalCount = 0;
        foreach (var template in templates)
        {
            var due = await planner.DueAsync(template, today, ct);
            if (due.Count > 0)
                totalCount += await SendNotificationsAsync(template, due, ct);
        }
        return totalCount;
    }

    private async Task<int> SendNotificationsAsync(OccasionTemplate template, List<OccasionSms> due, CancellationToken ct)
    {
        int counter = 0;
        foreach (var sms in due)
        {
            // Runs outside any request (tenant scope 0): bypass the tenant filter and scope explicitly (SEC-DB01).
            // Soft-deleted notifications still count as sent, so a deleted log row never causes a second SMS.
            // Rows without an occasion key were sent by the version before the key existed: they count for their own day.
            bool exists = await uow.Notifications
                                .IgnoreQueryFilters()
                                .AnyAsync(x =>
                                 x.TenantId == template.TenantId &&
                                 x.PersonId == sms.PersonId &&
                                 (x.OccasionKey == sms.OccasionKey ||
                                  (x.OccasionKey == null && x.TemplateId == template.Id && x.IsSms && x.SendAt.Date == DateTime.Now.Date))
                                , ct);
            if (exists)
            {
                continue;
            }
            var text = renderer.Render(template.Text, sms.Values);

            var notif = NotificationEntity.Public
            (
                tenantId: template.TenantId,
                mobile: sms.Mobile,
                text: text,
                personId: sms.PersonId,
                templateId: template.Id,
                createdById: SeedConstants.AdminId
            );
            notif.OccasionKey = sms.OccasionKey;
            uow.Notifications.Add(notif);


            var notifSaveRes = await uow.SaveChangesAsync(ct);
            if (notifSaveRes.IsFailure)
                return 0;

            var sendSMSRes = await smsSender.SendSmsAsync(template.TenantId, sms.Mobile, text, ct);
            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notif.SetSuccess(data.MessageId, data.Cost);
            }
            else
            {
                notif.SetFailed(sendSMSRes.Message);
            }
            await uow.SaveChangesAsync(default);//not cancelable

            counter++;
        }
        return counter;
    }
}

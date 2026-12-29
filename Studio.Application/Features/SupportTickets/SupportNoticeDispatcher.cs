using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;

namespace Studio.Application.Features.SupportTickets;

/// <summary>
/// Sends the waiting notices to whichever channel is selected at this moment. Run by the worker in system scope; each
/// notice is saved on its own, so a later failure never repeats one already sent.
/// </summary>
public sealed class SupportNoticeDispatcher(IStudioUnitOfWork uow, ISupportTicketStore store, IEnumerable<ISupportNotifier> notifiers)
{
    public const int MaxAttempts = 6;
    private const int Batch = 20;

    public async Task RunAsync(DateTime utcNow, string environment, CancellationToken ct)
    {
        var due = await store.GetDueNoticesAllTenantsAsync(utcNow, Batch, ct);
        if (due.Count == 0)
            return;

        var setting = await store.GetSettingAsync(ct);
        var channel = setting?.Channel ?? SupportNotificationChannel.Off;
        var notifier = notifiers.FirstOrDefault(x => x.Channel == channel);

        foreach (var notice in due)
        {
            if (notifier == null)
            {
                // Skipped for good: switching a channel on later must not flood it with old reports.
                notice.AbandonedUtc = utcNow;
                notice.LastError = "اطلاع‌رسانی خاموش بود";
            }
            else
            {
                var ticket = notice.Ticket;
                var text = SupportTicketRules.NoticeText(environment, ticket.Id,
                    await store.GetTenantNameAsync(notice.TenantId, ct), ticket.Severity, ticket.PageUrl, ticket.Kind);
                var error = notifier.IsConfigured
                    ? await notifier.SendAsync(setting.ChatIdOf(channel), text, ct)
                    : "توکن کانال در تنظیمات سرور نیست";

                notice.Attempts++;
                notice.Channel = channel;
                notice.LastError = SupportTicketRules.Limit(error, SupportTicketOutbox.ErrorMaxLength);
                if (error == null)
                    notice.SentUtc = utcNow;
                else if (notice.Attempts >= MaxAttempts)
                    notice.AbandonedUtc = utcNow;
                else
                    notice.NextAttemptUtc = utcNow.AddMinutes(1 << (notice.Attempts - 1));
            }

            await uow.SaveChangesAsync(ct);
        }
    }
}

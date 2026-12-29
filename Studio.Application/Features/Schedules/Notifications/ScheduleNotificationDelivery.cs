using Microsoft.Extensions.Logging;
using Studio.Application.Common.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;
using NotificationEntity = Studio.Domain.Entities.Notification;

namespace Studio.Application.Features.Schedules.Notifications;

/// <summary>Background delivery of Schedule-owned work. Caller holds ScheduleNotificationLock for the tenant.</summary>
public sealed class ScheduleNotificationDelivery(
    IStudioUnitOfWork uow, IScheduleNotifications schedules, ISmsSender sender, ILogger<ScheduleNotificationDelivery> logger)
{
    public async Task ProcessAsync(NotificationSchedule work, CancellationToken ct)
    {
        if (work.EntityName != nameof(Schedule) || work.Canceled || work.SentAt != null)
            return;
        var schedule = (await schedules.CaptureSchedulesAsync([work.EntityId], ct)).SingleOrDefault(x => x.TenantId == work.TenantId);
        var key = work.TemplateKey;
        if (schedule?.IsActive != true || key == null
            || key != ScheduleMessageCatalog.DepositLinkKind && !ScheduleNotificationPlan.BroadcastKeys.Contains(key))
        {
            await CancelAsync(work, "نوبت یا نوع پیام دیگر معتبر نیست", ct);
            return;
        }
        // Deposit-link rows: no setting at all; the text and the recipient were chosen in the payment popup.
        // Every other message is read from the photo topic's settings at send time.
        var isPayLink = key == ScheduleMessageCatalog.DepositLinkKind;
        var template = isPayLink ? null : await uow.ResolveScheduleMessageAsync(key, schedule.ScheduleId, true, ct);
        if (!isPayLink && template == null)
        {
            await CancelAsync(work, "ارسال پیام برای موضوع این نوبت غیرفعال است", ct);
            return;
        }
        var eventTime = ScheduleNotificationPlan.EventTime(schedule);
        if ((key is ScheduleReminder.ScheduleReminderKey or ScheduleNotify.AfterReservScheduleKey) && eventTime <= DateTime.Now)
        {
            await CancelAsync(work, "زمان نوبت گذشته است", ct);
            return;
        }
        if (key == ScheduleReminder.ScheduleReminderKey && schedule.State != ScheduleBookingState.Confirmed
            || key == ScheduleReminder.ScheduleFinalizedKey && schedule.DepositBalance <= 0)
        {
            await CancelAsync(work, "وضعیت نوبت تغییر کرده است", ct);
            return;
        }
        if (key == ScheduleNotify.AfterReservScheduleKey && !schedule.RequiresDeposit)
        {
            await CancelAsync(work, "برای این نوبت پرداخت بیعانه الزامی نیست", ct);
            return;
        }
        if (key == ScheduleReminder.ScheduleReminderKey)
        {
            var due = NotificationSchedule.ReminderTime(eventTime, template.SendHoursToEvent);
            if (work.SendAt != due)
            {
                work.SendAt = due;
                await SaveAsync(ct);
            }
            if (due > DateTime.Now)
                return;
        }
        if (isPayLink)
        {
            if (!work.PersonId.HasValue || schedule.DepositBalance > 0 || string.IsNullOrWhiteSpace(work.CustomTemplateText)
                || !await uow.ShortUrls.AsNoTracking().AnyAsync(x => x.TenantId == work.TenantId
                    && x.ShortUrlType == ShortUrlTypes.ScheduleDeposit && x.TypeEntityId == schedule.ScheduleId
                    && x.IsActive && (x.ExpiresAt == null || x.ExpiresAt > DateTime.Now)
                    && work.CustomTemplateText.Contains(x.Token), ct))
            {
                await CancelAsync(work, "لینک پرداخت بیعانه دیگر معتبر نیست", ct);
                return;
            }
        }
        var family = await uow.Families.AsNoTracking().Where(x => x.Id == schedule.FamilyId && x.TenantId == work.TenantId)
            .Select(x => new
            {
                x.Title, x.FatherId, FatherMobile = x.Father.Mobile, FatherTenant = (int?)x.Father.TenantId,
                x.MotherId, MotherMobile = x.Mother.Mobile, MotherTenant = (int?)x.Mother.TenantId
            }).SingleOrDefaultAsync(ct);
        if (family == null)
        {
            await CancelAsync(work, "خانواده یافت نشد", ct);
            return;
        }
        // The photo topic's father/mother flags pick the recipients; a single-parent message falls back to the other
        // parent's mobile when the intended one is unreachable. Deposit links pass both flags and keep their old behaviour.
        var parents = ParentRecipientResolver.Resolve(isPayLink || template.SendToFather, isPayLink || template.SendToMother,
            new ParentRecipientResolver.Parent(family.FatherId, family.FatherMobile, family.FatherTenant == work.TenantId),
            new ParentRecipientResolver.Parent(family.MotherId, family.MotherMobile, family.MotherTenant == work.TenantId));
        if (parents.Count == 0)
            logger.LogInformation("Tenant {TenantId} appointment {ScheduleId} message {TemplateKey} has no reachable parent",
                work.TenantId, schedule.ScheduleId, key);
        var recipients = parents.ToDictionary(x => x.PersonId.Value, x => x.Mobile);
        var text = isPayLink ? work.CustomTemplateText
            : ScheduleNotify.GenerateTextForReserv(template.TemplateText, schedule.TopicTitle, family.Title,
                schedule.Date, schedule.Time.HasValue ? schedule.Time.Value.ToTime() : "نامشخص",
                await CustomerPanelLink.ForAsync(uow, work.TenantId, template.TemplateText, ct));
        foreach (var person in recipients.Where(x => !work.PersonId.HasValue || work.PersonId == x.Key))
        {
            if (await uow.Notifications.AnyAsync(x => x.TenantId == work.TenantId && x.NotificationScheduleId == work.Id && x.PersonId == person.Key, ct))
                continue;
            var notification = NotificationEntity.Full(work.TenantId, person.Value, text, person.Key, null,
                work.CreatedById > 0 ? work.CreatedById : SeedConstants.AdminId, null, work.Id, null, schedule.ScheduleId);
            uow.Notifications.Add(notification);
            var saved = await uow.SaveChangesAsync(ct);
            if (saved.ErrorType == ErrorType.Conflict)
                continue;
            if (!saved.Success)
                throw new InvalidOperationException("Schedule SMS log could not be saved.");
            var sent = await sender.SendSmsAsync(work.TenantId, person.Value, text, ct);
            if (sent.Success)
                notification.SetSuccess(sent.Data.MessageId, sent.Data.Cost);
            else
                notification.SetFailed(sent.Message);
            await SaveAsync(CancellationToken.None);
        }
        work.SentAt = DateTime.Now;
        await SaveAsync(ct);
    }

    private async Task CancelAsync(NotificationSchedule work, string reason, CancellationToken ct)
    {
        work.SetCancel(SeedConstants.AdminId);
        work.CancelDesc = reason;
        await SaveAsync(ct);
    }
    private async Task SaveAsync(CancellationToken ct)
    {
        if (!(await uow.SaveChangesAsync(ct)).Success)
            throw new InvalidOperationException("Schedule notification processing could not be saved.");
    }
}

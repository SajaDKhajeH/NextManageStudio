using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Features.NotificationTemplates;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;
using NotificationEntity = Studio.Domain.Entities.Notification;

namespace Studio.Application.Features.Schedules.Notifications;

/// <summary>Background delivery of Schedule-owned work. Caller holds ScheduleNotificationLock for the tenant.</summary>
public sealed class ScheduleNotificationDelivery(IStudioUnitOfWork uow, IScheduleNotifications schedules, ISmsSender sender)
{
    public async Task ProcessAsync(NotificationSchedule work, CancellationToken ct)
    {
        if (work.EntityName != nameof(Schedule) || work.Canceled || work.SentAt != null)
            return;
        var schedule = (await schedules.CaptureSchedulesAsync([work.EntityId], ct)).SingleOrDefault(x => x.TenantId == work.TenantId);
        var key = await uow.NotificationTemplates.AsNoTracking().Where(x => x.Id == work.TemplateId && x.TenantId == work.TenantId)
            .Select(x => x.Key).SingleOrDefaultAsync(ct);
        if (schedule?.IsActive != true || key == null)
        {
            await CancelAsync(work, "نوبت یا قالب دیگر معتبر نیست", ct);
            return;
        }
        // Deposit-link rows (internal SchedulePayUrl marker): no on/off switch; recipients come from the popup.
        var isPayLink = key == PayUrl.SchedulePayUrlKey;
        var template = await uow.ResolveScheduleNotificationTemplateAsync(key, schedule.ScheduleId, !isPayLink, ct);
        if (template == null || template.Id <= 0 || !isPayLink && !template.SendSms)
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
        if (key == ScheduleNotify.AfterReservScheduleKey && schedule.RequiresDeposit)
        {
            await CancelAsync(work, "برای این نوبت پرداخت بیعانه الزامی است", ct);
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
        var recipients = new Dictionary<long, string>();
        if ((isPayLink || template.SendToFather) && family.FatherId.HasValue && family.FatherTenant == work.TenantId && family.FatherMobile.IsValidMobile())
            recipients[family.FatherId.Value] = family.FatherMobile;
        if ((isPayLink || template.SendToMother) && family.MotherId.HasValue && family.MotherTenant == work.TenantId && family.MotherMobile.IsValidMobile())
            recipients[family.MotherId.Value] = family.MotherMobile;
        var text = isPayLink ? work.CustomTemplateText
            : ScheduleNotify.GenerateTextForReserv(template.TemplateText, schedule.TopicTitle, family.Title,
                schedule.Date, schedule.Time.HasValue ? schedule.Time.Value.ToTime() : "نامشخص");
        foreach (var person in recipients.Where(x => !work.PersonId.HasValue || work.PersonId == x.Key))
        {
            if (await uow.Notifications.AnyAsync(x => x.TenantId == work.TenantId && x.NotificationScheduleId == work.Id && x.PersonId == person.Key, ct))
                continue;
            var notification = NotificationEntity.Full(work.TenantId, person.Value, text, person.Key, template.Id,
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

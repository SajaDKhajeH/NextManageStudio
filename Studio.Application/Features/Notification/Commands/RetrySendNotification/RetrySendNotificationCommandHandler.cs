using Studio.Application.Common.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;
using NotificationEntity = Studio.Domain.Entities.Notification;

namespace Studio.Application.Features.Notification.Commands.RetrySendNotification;

public class RetrySendNotificationCommandHandler(ISmsSender smsSender, IStudioUnitOfWork uow, IScheduleNotifications schedules)
    : IRequestHandler<RetrySendNotificationCommand, Result<List<Result>>>
{
    public async Task<Result<List<Result>>> Handle(RetrySendNotificationCommand request, CancellationToken ct)
    {
        // An OTP is never re-sent (SEC-N05): it has usually expired, and staff do not see those rows.
        var notifications = await uow.Notifications.Where(x => x.FailedTime != null && x.SentTime == null
            && !x.Canceled && x.OTPCode == null && request.Ids.Contains(x.Id)).ToListAsync(ct);
        List<Result> results = [];
        foreach (var notification in notifications)
        {
            var source = notification.NotificationScheduleId == null ? null : await uow.NotificationSchedules.AsNoTracking()
                .Where(x => x.Id == notification.NotificationScheduleId && x.TenantId == notification.TenantId)
                .Select(x => new { x.EntityName, Key = x.TemplateKey ?? x.Template.Key }).SingleOrDefaultAsync(ct);
            if (notification.NotificationScheduleId != null && source == null
                || source?.EntityName == "ProjectTime" && ScheduleNotificationPlan.Keys.Contains(source.Key))
            {
                results.Add(Result.Invalid("کار صف قدیمی معتبر نیست و نیاز به بررسی دارد"));
                continue;
            }
            if (source?.EntityName != nameof(Schedule) || !ScheduleNotificationPlan.Keys.Contains(source.Key))
            {
                results.Add(await SendAsync(notification, ct));
                continue;
            }
            results.Add(await uow.ExecuteInTransactionAsync(async txCt =>
            {
                await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(notification.TenantId), txCt);
                var work = await uow.NotificationSchedules.AsNoTracking().Where(x => x.Id == notification.NotificationScheduleId
                    && !x.Canceled).SingleOrDefaultAsync(txCt);
                var schedule = work == null ? null : (await schedules.CaptureSchedulesAsync([work.EntityId], txCt))
                    .SingleOrDefault(x => x.TenantId == notification.TenantId);
                var eligible = schedule?.IsActive == true && await uow.Notifications.AsNoTracking().AnyAsync(x =>
                    x.Id == notification.Id && x.FailedTime != null && x.SentTime == null && !x.Canceled, txCt);
                if (source.Key is ScheduleReminder.ScheduleReminderKey or ScheduleReminder.ScheduleFinalizedKey)
                    eligible &= schedule?.State == ScheduleBookingState.Confirmed;
                if (source.Key == ScheduleNotify.AfterReservScheduleKey)
                    eligible &= schedule?.State == ScheduleBookingState.Reserved;
                if (eligible)
                {
                    var template = await uow.ResolveScheduleMessageAsync(source.Key, schedule.ScheduleId, true, txCt);
                    if (template != null)
                    {
                        // Retry is valid for whoever the same father/mother policy (including its one-parent
                        // fallback) would select now, so a fallback-attributed notification is not rejected.
                        var family = await uow.Families.AsNoTracking()
                            .Where(x => x.Id == schedule.FamilyId)
                            .Select(x => new
                            {
                                x.FatherId, FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                                x.MotherId, MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
                            }).SingleOrDefaultAsync(txCt);
                        eligible = family != null && ParentRecipientResolver.Resolve(
                            template.SendToFather, template.SendToMother,
                            new ParentRecipientResolver.Parent(family.FatherId, family.FatherMobile),
                            new ParentRecipientResolver.Parent(family.MotherId, family.MotherMobile))
                            .Any(x => x.PersonId == notification.PersonId);
                    }
                    else
                    {
                        eligible = false;
                    }
                    if (eligible && source.Key == ScheduleReminder.ScheduleReminderKey)
                    {
                        var eventTime = schedule.Date.ToMiladi().Date.Add(schedule.Time ?? new TimeSpan(9, 0, 0));
                        eligible = eventTime > DateTime.Now
                            && work.SendAt == NotificationSchedule.ReminderTime(eventTime, template.SendHoursToEvent);
                    }
                }
                return eligible ? await SendAsync(notification, txCt) : Result.Invalid("پیام نوبت قدیمی یا نامعتبر است و ارسال مجدد نمی‌شود");
            }, ct));
        }
        return Result<List<Result>>.Ok(results);
    }

    private async Task<Result> SendAsync(NotificationEntity notification, CancellationToken ct)
    {
        var sent = await smsSender.SendSmsAsync(notification.TenantId, notification.Mobile, notification.Text, ct);
        if (sent.Success)
        {
            notification.FailedTime = null;
            notification.SetSuccess(sent.Data.MessageId, sent.Data.Cost);
        }
        else
            notification.SetFailed(sent.Message);
        var saved = await uow.SaveChangesAsync(ct);
        return !saved.Success ? saved : sent.Success ? Result.Ok() : Result.Failed(sent.Message);
    }
}

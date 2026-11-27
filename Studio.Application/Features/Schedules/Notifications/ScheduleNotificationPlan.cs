using Studio.Application.Constants;
using Studio.Domain.Entities;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Notifications;

/// <summary>Reconciles real Schedule transitions; Project/ProjectTime are not notification owners.</summary>
public static class ScheduleNotificationPlan
{
    public static readonly string[] BroadcastKeys =
    [
        ScheduleReminder.ScheduleTimeChangedKey, ScheduleReminder.ScheduleFinalizedKey,
        ScheduleReminder.ScheduleReminderKey, ScheduleNotify.AfterReservScheduleKey
    ];
    public static readonly string[] Keys =
    [
        .. BroadcastKeys, ScheduleNotify.DepositPaymentReminderKey,
        ScheduleNotify.DepositPaymentExpiredKey, PayUrl.SchedulePayUrlKey
    ];

    public static bool SameValues(ScheduleNotificationSnapshot before, ScheduleNotificationSnapshot after)
        => before.Date == after.Date && before.Time == after.Time && before.State == after.State
            && before.FamilyId == after.FamilyId && before.PhotoTopicId == after.PhotoTopicId;

    public static IReadOnlyList<NotificationSchedule> Apply(ScheduleNotificationSnapshot before,
        ScheduleNotificationSnapshot after, IReadOnlyDictionary<string, NotificationTemplate> templates,
        IList<NotificationSchedule> existing, Guid operationId, DateTime now)
    {
        var schedule = after ?? before;
        if (schedule == null || operationId == Guid.Empty)
            throw new ArgumentException("A schedule and a non-empty operation id are required.");
        var rows = existing.Where(x => x.TenantId == schedule.TenantId && x.EntityName == nameof(Schedule)
            && x.EntityId == schedule.ScheduleId).ToArray();
        if (rows.Any(x => x.OperationId == operationId))
            return [];
        if (before != null && after != null && SameValues(before, after))
            return [];

        var moved = before != null && after != null && (before.Date != after.Date || before.Time != after.Time);
        var pendingBooking = rows.Any(x => !x.Canceled && x.SentAt == null
            && x.TemplateId == templates.GetValueOrDefault(ScheduleNotify.AfterReservScheduleKey)?.Id);
        foreach (var row in rows.Where(x => !x.Canceled && x.SentAt == null))
            row.SetCancel(SeedConstants.AdminId);
        if (after == null || !after.IsActive)
            return [];

        var added = new List<NotificationSchedule>();
        void Add(string key, DateTime sendAt)
        {
            if (!templates.TryGetValue(key, out var template) || !template.Active || !template.SendSms || template.Id <= 0)
                return;
            var row = new NotificationSchedule(nameof(Schedule), after.ScheduleId, sendAt, template.Id)
            {
                TenantId = after.TenantId, CreatedById = SeedConstants.AdminId, OperationId = operationId
            };
            existing.Add(row);
            added.Add(row);
        }
        if ((before == null || pendingBooking && !moved) && after.State == ScheduleBookingState.Reserved)
            Add(ScheduleNotify.AfterReservScheduleKey, now);
        if (before != null)
        {
            if (moved)
                Add(ScheduleReminder.ScheduleTimeChangedKey, now);
            if (before.State == ScheduleBookingState.Reserved && after.State == ScheduleBookingState.Confirmed)
                Add(ScheduleReminder.ScheduleFinalizedKey, now);
        }
        if (after.State == ScheduleBookingState.Confirmed
            && templates.TryGetValue(ScheduleReminder.ScheduleReminderKey, out var reminder))
        {
            var eventTime = after.Date.ToMiladi().Date.Add(after.Time ?? new TimeSpan(9, 0, 0));
            if (eventTime > now)
                Add(ScheduleReminder.ScheduleReminderKey, NotificationSchedule.ReminderTime(eventTime, reminder.SendHoursToEvent));
        }
        return added;
    }
}

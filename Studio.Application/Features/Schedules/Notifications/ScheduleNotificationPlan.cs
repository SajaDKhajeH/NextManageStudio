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
    /// <summary>
    /// Deposit follow-ups queued by staff from the payment popup. They cannot be switched off per photo topic and
    /// their recipients are chosen in the popup; the topic only supplies their default text.
    /// </summary>
    public static readonly string[] DepositKeys =
    [
        ScheduleNotify.DepositPaymentReminderKey, ScheduleNotify.DepositPaymentExpiredKey
    ];
    public static readonly string[] Keys = [.. BroadcastKeys, .. DepositKeys];

    /// <summary>Appointment start; a booking without a time counts from 09:00.</summary>
    public static DateTime EventTime(ScheduleNotificationSnapshot schedule)
        => schedule.Date.ToMiladi().Date.Add(schedule.Time ?? new TimeSpan(9, 0, 0));

    public static bool SameValues(ScheduleNotificationSnapshot before, ScheduleNotificationSnapshot after)
        => before.Date == after.Date && before.Time == after.Time && before.State == after.State
            && before.FamilyId == after.FamilyId && before.PhotoTopicId == after.PhotoTopicId
            && before.DepositBalance > 0 == after.DepositBalance > 0;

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
        var eventTime = EventTime(after);
        var upcoming = eventTime > now;

        // After booking: once, for an upcoming appointment that does not require a deposit.
        if ((before == null || pendingBooking && !moved) && upcoming && !after.RequiresDeposit)
            Add(ScheduleNotify.AfterReservScheduleKey, now);
        if (before != null)
        {
            // Date or time changed.
            if (moved)
                Add(ScheduleReminder.ScheduleTimeChangedKey, now);
            // Confirmed: the first deposit arrived (in person, online or by cheque), whether or not it was required.
            if (before.DepositBalance <= 0 && after.DepositBalance > 0)
                Add(ScheduleReminder.ScheduleFinalizedKey, now);
        }
        // Reminder: only for an upcoming, confirmed appointment.
        if (upcoming && after.State == ScheduleBookingState.Confirmed
            && templates.TryGetValue(ScheduleReminder.ScheduleReminderKey, out var reminder))
            Add(ScheduleReminder.ScheduleReminderKey, NotificationSchedule.ReminderTime(eventTime, reminder.SendHoursToEvent));
        return added;
    }
}

using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts.Notifications;

/// <summary>
/// Turns what the evaluation did into outbox rows (inside the same transaction). Only rules with SMS switched on queue
/// anything. Each row has a deterministic idempotency key; callers skip keys that already exist.
/// </summary>
public static class AlertNotificationPlanner
{
    public static List<AlertOutbox> Plan(
        AlertSettings settings, IReadOnlyCollection<Alert> created, IReadOnlyCollection<AlertEvent> events,
        IReadOnlyDictionary<long, Alert> alertsById, IReadOnlyList<AlertRule> rules, IReadOnlyList<AlertStaff> staff, DateTime now)
    {
        var rows = new List<AlertOutbox>();
        if (settings is not { Enabled: true })
            return rows;
        var ruleById = rules.ToDictionary(r => r.Id);

        void Queue(Alert alert, AlertOutboxKind kind, long discriminator = 0)
        {
            if (alert.Status != AlertStatus.Active || !ruleById.TryGetValue(alert.RuleId, out var rule) || !rule.Enabled || !rule.Sms
                || !settings.IsCategoryEnabled(alert.Category))
                return;
            foreach (var s in AlertNotificationRules.Recipients(alert, rule, staff))
                rows.Add(new AlertOutbox
                {
                    AlertId = alert.Id, UserId = s.UserId, Kind = kind, Status = AlertOutboxStatus.Pending, DueAtUtc = now,
                    IdempotencyKey = AlertNotificationRules.Key(kind, alert.Id, s.UserId, discriminator),
                });
        }

        foreach (var alert in created)
            Queue(alert, AlertOutboxKind.Initial);

        foreach (var e in events.Where(e => e.AlertId != null))
        {
            if (!alertsById.TryGetValue(e.AlertId!.Value, out var alert))
                continue;
            if (e.Type == AlertEventType.Escalated)
                Queue(alert, AlertOutboxKind.Escalation);
            else if (e.Type == AlertEventType.Reminder && ruleById.TryGetValue(alert.RuleId, out var rule))
                Queue(alert, AlertOutboxKind.Reminder, AlertNotificationRules.ReminderRound(alert, rule, now));
        }

        // The same key may be produced twice in one pass (e.g. two events): keep one.
        return rows.GroupBy(r => r.IdempotencyKey).Select(g => g.First()).ToList();
    }
}

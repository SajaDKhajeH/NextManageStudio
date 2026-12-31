using Studio.Application.Features.Flows;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts;

/// <summary>
/// Decides, for one tenant and one moment, what happens to every alert: stays (updated), is resolved, is cancelled, or is
/// created. It only mutates the supplied entities; saving, locking and transactions belong to the caller.
/// <para>
/// <b>Resolved</b> = the source really stopped matching under the same governing rule. <b>Cancelled</b> = the alert is no
/// longer this rule's business (module/category/rule off or changed, another rule now governs). A condition whose read
/// failed is "unknown": its alerts are left exactly as they are.
/// </para>
/// </summary>
public static class AlertReconciler
{
    public sealed record Input(
        DateTime Now,
        AlertSettings Settings,
        IReadOnlyList<AlertRule> Rules,
        IReadOnlyList<Alert> Active,
        IReadOnlyDictionary<string, AlertFactResult> Facts,
        string Currency);

    public sealed class Output
    {
        public List<Alert> ToCreate { get; } = [];
        /// <summary>Events of alerts that already exist (their ids are known).</summary>
        public List<AlertEvent> Events { get; } = [];
        /// <summary>Alert → event of an alert created in this run; persisted after the alert has its id.</summary>
        public List<(Alert Alert, AlertEvent Event)> CreatedEvents { get; } = [];
        public int Updated { get; set; }
        public int Resolved { get; set; }
        public int Cancelled { get; set; }
        public int Skipped { get; set; }
    }

    public static Output Reconcile(Input input)
    {
        var now = input.Now;
        var output = new Output();
        var settings = input.Settings;
        var rulesWithScope = input.Rules.Select(r => (Rule: r, Scope: AlertScope.From(r.Scopes))).ToList();

        bool Eligible(string condition)
        {
            var info = AlertCatalog.Find(condition);
            return info is { Supported: true } && settings is { Enabled: true } && settings.IsCategoryEnabled(info.Category);
        }

        // 1) What should exist now, and which rule governs each present record.
        var desired = new Dictionary<string, (AlertFact Fact, AlertRule Rule)>();
        var present = new Dictionary<string, AlertRule>();
        foreach (var (condition, result) in input.Facts)
        {
            if (result.Failed || !Eligible(condition))
                continue;
            foreach (var fact in result.Facts)
            {
                var rule = AlertEvaluator.SelectRule(fact, rulesWithScope);
                if (rule is null)
                    continue;
                present[fact.Key] = rule;
                if (AlertEvaluator.ThresholdReached(rule, fact, now))
                    desired[fact.Key] = (fact, rule);
            }
        }

        // 2) What happens to the alerts that exist.
        var kept = new HashSet<string>();
        foreach (var alert in input.Active.Where(a => a.Status == AlertStatus.Active))
        {
            // Alerts of the flows come from an event and have no rule: only time or the module being off ends them here.
            if (FlowAlerts.Is(alert))
            {
                if (settings is not { Enabled: true })
                    Finish(output, alert, AlertStatus.Cancelled, "مرکز هشدارها خاموش است", now);
                else if (now - alert.CreatedAtUtc >= TimeSpan.FromDays(FlowAlerts.KeepDays))
                    Finish(output, alert, AlertStatus.Resolved, $"{FlowAlerts.KeepDays} روز از این هشدار گذشت", now);
                continue;
            }

            var key = AlertFact.Compose(alert.Condition, alert.SourceKind, alert.SourceId, alert.OccurrenceKey);
            var rule = input.Rules.FirstOrDefault(r => r.Id == alert.RuleId);

            if (!Eligible(alert.Condition))
            {
                Finish(output, alert, AlertStatus.Cancelled, "ماژول یا دسته‌بندی هشدار غیرفعال است", now);
                continue;
            }
            if (rule is null || !rule.Enabled)
            {
                Finish(output, alert, AlertStatus.Cancelled, "قانون غیرفعال شد", now);
                continue;
            }
            if (!input.Facts.TryGetValue(alert.Condition, out var read) || read.Failed)
            {
                output.Skipped++; // unknown ≠ false: never resolve on a failed or missing read
                kept.Add(key);
                continue;
            }
            if (AlertRuleRules.Fingerprint(rule, AlertScope.From(rule.Scopes)) != alert.RuleFingerprint)
            {
                Finish(output, alert, AlertStatus.Cancelled, "قانون تغییر کرد", now);
                continue;
            }

            if (desired.TryGetValue(key, out var d))
            {
                if (d.Rule.Id != alert.RuleId)
                {
                    Finish(output, alert, AlertStatus.Cancelled, "قانون مؤثر تغییر کرد", now);
                    continue;
                }
                Update(output, alert, rule, d.Fact, now, input.Currency);
                kept.Add(key);
            }
            else if (present.TryGetValue(key, out var governing) && governing.Id != alert.RuleId)
                Finish(output, alert, AlertStatus.Cancelled, "قانون مؤثر تغییر کرد", now);
            else
                Finish(output, alert, AlertStatus.Resolved, "شرط دیگر برقرار نیست", now);
        }

        // 3) What must be created (one active alert per condition + source + occurrence).
        foreach (var (key, (fact, rule)) in desired)
        {
            if (kept.Contains(key))
                continue;
            var alert = new Alert
            {
                RuleId = rule.Id,
                Condition = fact.Condition,
                Category = rule.Category,
                SourceKind = fact.SourceKind,
                EntityId = fact.EntityId,
                SourceId = fact.SourceId,
                OccurrenceKey = fact.Occurrence,
                FamilyId = fact.FamilyId,
                Title = rule.Title,
                CustomerName = Trim(fact.Customer, 200),
                OwnerUserId = fact.OwnerId,
                OwnerUserIds = OwnerList(fact),
                OwnerName = Trim(fact.OwnerName, 200),
                Priority = rule.Priority,
                Status = AlertStatus.Active,
                Detail = AlertEvaluator.BuildDetail(rule, fact, now, input.Currency),
                RuleFingerprint = AlertRuleRules.Fingerprint(rule, AlertScope.From(rule.Scopes)),
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
            };
            output.ToCreate.Add(alert);
            output.CreatedEvents.Add((alert, new AlertEvent { RuleId = rule.Id, AtUtc = now, Type = AlertEventType.Created }));
        }
        return output;
    }

    private static void Finish(Output output, Alert alert, AlertStatus status, string reason, DateTime now)
    {
        alert.Status = status;
        alert.ResolvedAtUtc = now;
        alert.UpdatedAtUtc = now;
        output.Events.Add(new AlertEvent
        {
            AlertId = alert.Id, RuleId = alert.RuleId, AtUtc = now, Text = reason,
            Type = status == AlertStatus.Resolved ? AlertEventType.Resolved : AlertEventType.Cancelled,
        });
        if (status == AlertStatus.Resolved) output.Resolved++; else output.Cancelled++;
    }

    /// <summary>Refreshes evidence and applies time-based escalation. Snoozing is per user and never stops any of this.</summary>
    private static void Update(Output output, Alert alert, AlertRule rule, AlertFact fact, DateTime now, string currency)
    {
        var changed = false;
        var detail = AlertEvaluator.BuildDetail(rule, fact, now, currency);
        if (alert.Detail != detail) { alert.Detail = detail; changed = true; }
        var owner = Trim(fact.OwnerName, 200);
        var owners = OwnerList(fact);
        if (alert.OwnerUserId != fact.OwnerId || alert.OwnerUserIds != owners || alert.OwnerName != owner)
        {
            alert.OwnerUserId = fact.OwnerId;
            alert.OwnerUserIds = owners;
            alert.OwnerName = owner;
            changed = true;
        }
        var customer = Trim(fact.Customer, 200);
        if (alert.CustomerName != customer) { alert.CustomerName = customer; changed = true; }
        if (alert.Title != rule.Title) { alert.Title = rule.Title; changed = true; }

        var age = now - alert.CreatedAtUtc;
        if (rule.EscalateHours > 0 && !alert.Escalated && age >= TimeSpan.FromHours(rule.EscalateHours))
        {
            alert.Escalated = true;
            alert.EscalatedAtUtc = now;
            Add(output, alert, AlertEventType.Escalated, now);
            changed = true;
        }
        if (rule.CriticalHours > 0 && alert.Priority != AlertPriority.Critical && age >= TimeSpan.FromHours(rule.CriticalHours))
        {
            alert.Priority = AlertPriority.Critical;
            Add(output, alert, AlertEventType.PriorityRaised, now);
            changed = true;
        }
        if (rule.ReminderHours > 0 && age >= TimeSpan.FromHours(rule.ReminderHours)
            && (alert.LastReminderAtUtc is null || now - alert.LastReminderAtUtc >= TimeSpan.FromHours(rule.ReminderHours)))
        {
            alert.LastReminderAtUtc = now;
            Add(output, alert, AlertEventType.Reminder, now);
            changed = true;
        }

        if (changed)
        {
            alert.UpdatedAtUtc = now;
            output.Updated++;
        }
    }

    private static void Add(Output output, Alert alert, AlertEventType type, DateTime now)
        => output.Events.Add(new AlertEvent { AlertId = alert.Id, RuleId = alert.RuleId, AtUtc = now, Type = type });

    /// <summary>Ids that do not fit are left out whole, never cut: half an id would be somebody else's.</summary>
    private static string OwnerList(AlertFact fact)
    {
        if (fact.OwnerIds.Count == 0)
            return null;
        var text = ",";
        foreach (var id in fact.OwnerIds.Distinct().OrderBy(x => x))
        {
            if (text.Length + id.ToString().Length + 1 > Alert.OwnerIdsMaxLength)
                break;
            text += id + ",";
        }
        return text;
    }

    private static string Trim(string text, int max) => text is null || text.Length <= max ? text : text[..max];
}

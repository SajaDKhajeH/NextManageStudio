using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Features.Alerts.Notifications;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts;

public sealed record AlertRunSummary(int Created, int Updated, int Resolved, int Cancelled, int Skipped, int UnreadableConditions, int Queued = 0);

/// <summary>
/// One evaluation pass for one tenant (called by the background worker). Never driven by a browser.
/// <para>
/// Order: decide which conditions to read (untracked, no lock) → read the authoritative sources set-based → take the tenant
/// lock, re-read settings/rules/active alerts and reconcile → save in bounded steps inside one transaction.
/// Idempotent: a repeated or concurrent run finds the alerts it would create already there (and the filtered unique index is
/// the backstop).
/// </para>
/// </summary>
public sealed class AlertEvaluationService(
    IStudioUnitOfWork uow, IAlertStore store, IAlertSourceReader reader, ILogger<AlertEvaluationService> logger)
{
    public async Task<AlertRunSummary> RunAsync(int tenantId, DateTime nowUtc, CancellationToken ct)
    {
        uow.UseTenant(tenantId);

        var peek = await store.PeekSettingsAsync(ct);
        var moduleOn = peek is { Enabled: true };
        if (!moduleOn && !await store.PeekHasActiveAlertsAsync(ct))
            return new AlertRunSummary(0, 0, 0, 0, 0, 0);

        IReadOnlyDictionary<string, AlertFactResult> facts = new Dictionary<string, AlertFactResult>();
        if (moduleOn)
        {
            var conditions = (await store.PeekEnabledConditionsAsync(ct))
                .Where(c => AlertCatalog.Find(c) is { Supported: true } info && peek.IsCategoryEnabled(info.Category))
                .Distinct().ToList();
            if (conditions.Count > 0)
                facts = await reader.ReadAsync(conditions, nowUtc, ct);
        }
        var currency = await store.IsTomanAsync(ct) ? "تومان" : "ریال";

        var result = await uow.ExecuteInTransactionAsync(async token =>
        {
            await uow.AcquireExclusiveLockAsync(AlertLocks.For(tenantId), token);

            var settings = await store.GetSettingsAsync(token);
            var rules = await store.GetRulesAsync(token);
            var active = await store.GetActiveAlertsAsync(token);
            var output = AlertReconciler.Reconcile(new AlertReconciler.Input(nowUtc, settings, rules, active, facts, currency));

            foreach (var e in output.Events)
                store.AddEvent(e);
            var save = await uow.SaveChangesAsync(token); // cancels/resolves first: frees the unique "one active alert" slots
            if (!save.Success)
                return Result<AlertRunSummary>.Failed(save.ErrorType, save.Message);

            if (output.ToCreate.Count > 0)
            {
                foreach (var a in output.ToCreate)
                    store.AddAlert(a);
                save = await uow.SaveChangesAsync(token);
                if (!save.Success)
                    return Result<AlertRunSummary>.Failed(save.ErrorType, save.Message);

                foreach (var (alert, ev) in output.CreatedEvents)
                {
                    ev.AlertId = alert.Id;
                    store.AddEvent(ev);
                }
                save = await uow.SaveChangesAsync(token);
                if (!save.Success)
                    return Result<AlertRunSummary>.Failed(save.ErrorType, save.Message);
            }

            // ---- staff SMS: queue (never send) inside the same transaction; delivery is a separate, re-checked step.
            var queued = await QueueNotificationsAsync(settings, rules, active, output, nowUtc, token);
            if (queued < 0)
                return Result<AlertRunSummary>.Failed(ErrorType.Failure, "ذخیره صف اعلان ناموفق بود");

            return Result<AlertRunSummary>.Ok(new AlertRunSummary(
                output.ToCreate.Count, output.Updated, output.Resolved, output.Cancelled, output.Skipped,
                facts.Values.Count(f => f.Failed), queued));
        }, ct);

        if (!result.Success)
        {
            logger.LogWarning("Alert evaluation for tenant {TenantId} did not complete: {Message}", tenantId, result.Message);
            return new AlertRunSummary(0, 0, 0, 0, 0, 0);
        }
        if (result.Data.UnreadableConditions > 0)
            logger.LogWarning("Alert evaluation for tenant {TenantId}: {Count} condition source(s) could not be read; their alerts were left untouched",
                tenantId, result.Data.UnreadableConditions);
        return result.Data;
    }

    /// <returns>Rows queued, or -1 when saving failed.</returns>
    private async Task<int> QueueNotificationsAsync(AlertSettings settings, IReadOnlyList<AlertRule> rules, IReadOnlyList<Alert> active,
        AlertReconciler.Output output, DateTime now, CancellationToken ct)
    {
        if (settings is not { Enabled: true })
            return 0;

        var alertsById = active.Concat(output.ToCreate).ToDictionary(a => a.Id);
        var wantsSms = rules.Any(r => r.Enabled && r.Sms);
        var digestDue = IsDigestDue(settings, now);
        if (!wantsSms && !digestDue)
            return 0;

        var staff = await store.GetStaffAsync(ct);
        var rows = wantsSms
            ? AlertNotificationPlanner.Plan(settings, output.ToCreate, output.Events, alertsById, rules, staff, now)
            : [];

        if (digestDue)
        {
            var today = AlertTime.ToTehran(now).Date;
            var stamp = long.Parse(today.ToString("yyyyMMdd"));
            // "Once per studio-local date": the date is recorded in the same transaction as the queued rows.
            settings.LastDigestLocalDate = today;
            rows.AddRange(staff.Where(s => s.CanView && !s.OwnOnly && !string.IsNullOrWhiteSpace(s.Mobile)).Select(s => new AlertOutbox
            {
                UserId = s.UserId, Kind = AlertOutboxKind.Digest, Status = AlertOutboxStatus.Pending, DueAtUtc = now,
                IdempotencyKey = AlertNotificationRules.Key(AlertOutboxKind.Digest, 0, s.UserId, stamp),
            }));
        }

        var existing = rows.Count == 0 ? [] : await store.GetExistingOutboxKeysAsync(rows.Select(r => r.IdempotencyKey).ToList(), ct);
        var fresh = rows.Where(r => !existing.Contains(r.IdempotencyKey)).ToList();
        foreach (var row in fresh)
            store.AddOutbox(row);
        if (fresh.Count == 0 && !digestDue)
            return 0;
        var save = await uow.SaveChangesAsync(ct);
        return save.Success ? fresh.Count : -1;
    }

    private static bool IsDigestDue(AlertSettings settings, DateTime now)
    {
        if (!settings.DigestEnabled)
            return false;
        var local = AlertTime.ToTehran(now);
        return TimeOnly.FromDateTime(local) >= settings.DigestTime && settings.LastDigestLocalDate?.Date != local.Date;
    }
}

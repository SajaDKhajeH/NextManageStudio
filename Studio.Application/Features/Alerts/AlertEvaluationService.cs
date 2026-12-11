using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts;

public sealed record AlertRunSummary(int Created, int Updated, int Resolved, int Cancelled, int Skipped, int UnreadableConditions);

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

            return Result<AlertRunSummary>.Ok(new AlertRunSummary(
                output.ToCreate.Count, output.Updated, output.Resolved, output.Cancelled, output.Skipped,
                facts.Values.Count(f => f.Failed)));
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
}

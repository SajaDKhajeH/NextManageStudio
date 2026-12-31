using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts.Notifications;

public sealed record AlertDeliverySummary(int Sent, int Deferred, int Skipped, int Failed);

/// <summary>
/// Delivers the queued alert SMS of one tenant through the existing <see cref="ISmsSender"/>.
/// <para>
/// Every row is re-checked at send time — module/category/rule still on, SMS still on for the rule, alert still active, the
/// recipient still active, authorized and holding a valid mobile number, not snoozed (escalations ignore snooze) — then
/// quiet hours (studio-local) and the per-user daily cap are applied by DEFERRING, never dropping. Each row is claimed and saved
/// before the provider is called, so a crash cannot make a retry send the same text immediately; only a crash between a
/// successful provider call and the "sent" save can repeat it after the claim window.
/// </para>
/// </summary>
public sealed class AlertSmsDeliveryService(
    IStudioUnitOfWork uow, IAlertStore store, ISmsSender sms, ILogger<AlertSmsDeliveryService> logger)
{
    private const int BatchSize = 50;
    private static readonly TimeSpan ClaimWindow = TimeSpan.FromMinutes(10);

    public async Task<AlertDeliverySummary> RunAsync(int tenantId, DateTime now, CancellationToken ct)
    {
        uow.UseTenant(tenantId);
        int sent = 0, deferred = 0, skipped = 0, failed = 0;

        var due = await store.GetDueOutboxAsync(now, BatchSize, ct);
        if (due.Count == 0)
            return new AlertDeliverySummary(0, 0, 0, 0);

        var settings = await store.PeekSettingsAsync(ct) ?? new AlertSettings();
        var staff = (await store.GetStaffAsync(ct)).ToDictionary(s => s.UserId);
        var alerts = await store.GetAlertsAsync(due.Where(d => d.AlertId != null).Select(d => d.AlertId!.Value).Distinct().ToList(), ct);
        var rules = await store.GetRulesByIdAsync(alerts.Values.Select(a => a.RuleId).Distinct().ToList(), ct);
        var states = await store.GetUserStatesAsync(alerts.Keys.ToList(), ct);
        var host = await store.GetTenantHostAsync(ct);
        var sentToday = await store.CountSentSinceAsync(AlertNotificationRules.LocalDayStartUtc(now), ct);
        var quiet = AlertNotificationRules.IsQuiet(TimeOnly.FromDateTime(AlertTime.ToTehran(now)), settings.QuietStart, settings.QuietEnd);
        var afterQuiet = AlertNotificationRules.NextAllowedUtc(now, settings.QuietStart, settings.QuietEnd);

        foreach (var row in due)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                // ---- eligibility (a row that can never be sent is closed, never retried)
                var digestCount = 0;
                if (row.Kind == AlertOutboxKind.Digest)
                {
                    if (!settings.Enabled || !settings.DigestEnabled || !staff.TryGetValue(row.UserId, out var d) || !d.CanView || d.OwnOnly)
                    {
                        Close(row, AlertOutboxStatus.Cancelled, "digest not applicable");
                        skipped++;
                        continue;
                    }
                    digestCount = (await store.GetSummaryAsync(new AlertViewer(d.UserId, d.IsAdmin, d.CanSeeFinance, d.IsAdmin), now, ct)).ActiveCount;
                    if (digestCount == 0)
                    {
                        Close(row, AlertOutboxStatus.Skipped, "nothing active");
                        skipped++;
                        continue;
                    }
                }
                else
                {
                    var reason = Ineligible(row, settings, alerts, rules, staff, states);
                    if (reason != null)
                    {
                        Close(row, AlertOutboxStatus.Cancelled, reason);
                        skipped++;
                        continue;
                    }
                }

                // ---- timing (deferral keeps the row pending)
                if (quiet)
                {
                    row.NextAttemptAtUtc = afterQuiet;
                    deferred++;
                    continue;
                }
                var already = sentToday.GetValueOrDefault(row.UserId);
                if (already >= settings.DailySmsCap)
                {
                    row.NextAttemptAtUtc = AlertNotificationRules.NextAllowedUtc(AlertNotificationRules.LocalDayStartUtc(now).AddDays(1), settings.QuietStart, settings.QuietEnd);
                    deferred++;
                    continue;
                }

                // ---- claim, send, record
                row.AttemptCount++;
                row.NextAttemptAtUtc = now + ClaimWindow;
                var claim = await uow.SaveChangesAsync(ct);
                if (!claim.Success)
                    continue;

                var result = await sms.SendSmsAsync(tenantId, staff[row.UserId].Mobile, AlertSmsMessages.Build(row.Kind, host, digestCount), ct);
                if (result.Success)
                {
                    row.Status = AlertOutboxStatus.Sent;
                    row.SentAtUtc = now;
                    row.NextAttemptAtUtc = null;
                    row.LastError = null;
                    sentToday[row.UserId] = already + 1;
                    sent++;
                    AddEvent(row, AlertEventType.NotificationSent, now, "پیامک اطلاع‌رسانی ارسال شد");
                }
                else
                {
                    failed++;
                    var backoff = AlertNotificationRules.Backoff(row.AttemptCount);
                    row.LastError = Truncate(result.Message, 300);
                    if (backoff is null || row.AttemptCount >= AlertNotificationRules.MaxAttempts)
                    {
                        row.Status = AlertOutboxStatus.Failed;
                        row.NextAttemptAtUtc = null;
                        AddEvent(row, AlertEventType.NotificationFailed, now, "ارسال پیامک اطلاع‌رسانی ناموفق بود");
                    }
                    else
                        row.NextAttemptAtUtc = now + backoff.Value;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogError(ex, "Alert SMS row {OutboxId} of tenant {TenantId} failed unexpectedly", row.Id, tenantId);
            }
            var save = await uow.SaveChangesAsync(ct);
            if (!save.Success)
                logger.LogWarning("Alert SMS state of tenant {TenantId} could not be saved: {Message}", tenantId, save.Message);
        }
        var final = await uow.SaveChangesAsync(ct);
        if (!final.Success)
            logger.LogWarning("Alert SMS state of tenant {TenantId} could not be saved: {Message}", tenantId, final.Message);
        return new AlertDeliverySummary(sent, deferred, skipped, failed);
    }

    private static string Ineligible(AlertOutbox row, AlertSettings settings, Dictionary<long, Alert> alerts, Dictionary<long, AlertRule> rules,
        Dictionary<long, AlertStaff> staff, Dictionary<(long AlertId, long UserId), AlertUserState> states)
    {
        if (!settings.Enabled)
            return "module off";
        if (row.AlertId is not { } alertId || !alerts.TryGetValue(alertId, out var alert) || alert.Status != AlertStatus.Active)
            return "alert not active";
        if (!settings.IsCategoryEnabled(alert.Category))
            return "category off";
        if (!rules.TryGetValue(alert.RuleId, out var rule) || !rule.Enabled || !rule.Sms)
            return "rule off";
        if (!staff.TryGetValue(row.UserId, out var recipient))
            return "recipient inactive";
        if (!AlertNotificationRules.Recipients(alert, rule, [recipient]).Any())
            return "recipient not authorized";
        // Snooze is personal and silences initial/reminder texts only; an escalation to a manager is never suppressed by it.
        if (row.Kind != AlertOutboxKind.Escalation && states.TryGetValue((alertId, row.UserId), out var state)
            && state.SnoozeUntilUtc is { } until && until > DateTime.UtcNow)
            return "snoozed";
        return null;
    }

    private static void Close(AlertOutbox row, AlertOutboxStatus status, string reason)
    {
        row.Status = status;
        row.NextAttemptAtUtc = null;
        row.LastError = Truncate(reason, 300);
    }

    private void AddEvent(AlertOutbox row, AlertEventType type, DateTime now, string text)
    {
        if (row.AlertId != null)
            store.AddEvent(new AlertEvent { AlertId = row.AlertId, AtUtc = now, Type = type, Text = text });
    }

    private static string Truncate(string text, int max) => text is null || text.Length <= max ? text : text[..max];
}

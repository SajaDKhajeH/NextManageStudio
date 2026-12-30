using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts;

/// <summary>Who is looking: decides which alerts and counts are visible.</summary>
/// <param name="OwnOnly">A designer or editor: only alerts of their own work, and only of rules that name the person of the work.</param>
public sealed record AlertViewer(long UserId, bool IsAdmin, bool CanSeeFinance, bool CanManage, bool OwnOnly = false);

public sealed record AlertListFilter(
    string Tab, string Category, string Priority, string Read, string Search, int PageIndex, int PageSize);

/// <summary>
/// Focused persistence port of the alert aggregate (instead of exposing more DbSets, see backend CLAUDE.md MAJ-01).
/// Changes are saved by the command's <c>IStudioUnitOfWork.SaveChangesAsync</c> — the store shares its context.
/// </summary>
public interface IAlertStore
{
    Task<AlertSettings> GetSettingsAsync(CancellationToken ct);
    /// <summary>The tenant's settings row, created (everything off) when missing.</summary>
    Task<AlertSettings> GetOrCreateSettingsAsync(CancellationToken ct);

    /// <summary>Whether every rule of <see cref="AlertReadyRules"/> is there (untracked).</summary>
    Task<bool> HasReadyRulesAsync(CancellationToken ct);
    /// <summary>Adds the ready-made rules the studio does not have yet. Call it under the tenant lock.</summary>
    Task AddReadyRulesAsync(AlertSettings settings, CancellationToken ct);

    Task<List<AlertRule>> GetRulesAsync(CancellationToken ct);

    // Evaluation support. The Peek* reads are untracked and made OUTSIDE the tenant lock only to decide what to read; the
    // evaluation itself re-reads settings, rules and alerts (tracked) inside the lock.
    Task<AlertSettings> PeekSettingsAsync(CancellationToken ct);
    Task<List<string>> PeekEnabledConditionsAsync(CancellationToken ct);
    Task<bool> PeekHasActiveAlertsAsync(CancellationToken ct);
    Task<List<Alert>> GetActiveAlertsAsync(CancellationToken ct);
    void AddAlert(Alert alert);
    void AddRule(AlertRule rule);
    void AddEvent(AlertEvent alertEvent);

    /// <summary>Makes the next save fail with a concurrency conflict when the row changed since the client read it.</summary>
    bool TrySetExpectedVersion(object entity, string version);
    string VersionOf(byte[] rowVersion);

    /// <summary>Cancels (not resolves) active alerts, their pending notification work, and writes the audit events.</summary>
    Task<int> CancelActiveAsync(long? ruleId, AlertCategory? category, string reason, DateTime now, long? actorId, CancellationToken ct);

    Task<AlertSummaryDto> GetSummaryAsync(AlertViewer viewer, DateTime now, CancellationToken ct);
    Task<(List<AlertDto> Items, int Total)> ListAsync(AlertViewer viewer, AlertListFilter filter, DateTime now, CancellationToken ct);
    Task<AlertReportDto> GetReportAsync(AlertViewer viewer, CancellationToken ct);

    /// <summary>An alert the viewer may see, tracked for update; null when missing or not visible.</summary>
    Task<Alert> GetVisibleAlertAsync(long id, AlertViewer viewer, CancellationToken ct);
    Task<AlertUserState> GetOrAddUserStateAsync(long alertId, long userId, CancellationToken ct);

    // Notifications
    Task<List<Notifications.AlertStaff>> GetStaffAsync(CancellationToken ct);
    Task<HashSet<string>> GetExistingOutboxKeysAsync(IReadOnlyCollection<string> keys, CancellationToken ct);
    void AddOutbox(AlertOutbox row);
    Task<List<AlertOutbox>> GetDueOutboxAsync(DateTime now, int take, CancellationToken ct);
    Task<Dictionary<long, Alert>> GetAlertsAsync(IReadOnlyCollection<long> ids, CancellationToken ct);
    Task<Dictionary<long, AlertRule>> GetRulesByIdAsync(IReadOnlyCollection<long> ids, CancellationToken ct);
    Task<Dictionary<(long AlertId, long UserId), AlertUserState>> GetUserStatesAsync(IReadOnlyCollection<long> alertIds, CancellationToken ct);
    Task<Dictionary<long, int>> CountSentSinceAsync(DateTime sinceUtc, CancellationToken ct);
    Task<string> GetTenantHostAsync(CancellationToken ct);
    Task<AlertLookupsDto> GetLookupsAsync(CancellationToken ct);
    Task<bool> IsTomanAsync(CancellationToken ct);
}

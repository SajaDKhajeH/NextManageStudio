using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Flows;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IAlertStore"/>
/// <remarks>Shares the request's <see cref="StudioDbContext"/> (tenant filters apply); never saves — the caller's unit of work does.</remarks>
public sealed class AlertStore(StudioDbContext db) : IAlertStore
{
    public Task<AlertSettings> GetSettingsAsync(CancellationToken ct)
        => db.Set<AlertSettings>().SingleOrDefaultAsync(ct);

    public async Task<AlertSettings> GetOrCreateSettingsAsync(CancellationToken ct)
    {
        var settings = await GetSettingsAsync(ct);
        if (settings != null)
            return settings;
        settings = new AlertSettings { UpdatedAtUtc = DateTime.UtcNow }; // global switch off, categories on
        db.Add(settings);
        return settings;
    }

    public async Task<bool> HasReadyRulesAsync(CancellationToken ct)
        => AlertReadyRules.Missing(await ConditionsAsync(ct), false, DateTime.UtcNow).Count == 0;

    public async Task AddReadyRulesAsync(AlertSettings settings, CancellationToken ct)
        => db.AddRange(AlertReadyRules.Missing(await ConditionsAsync(ct), settings.Enabled, DateTime.UtcNow));

    private Task<List<string>> ConditionsAsync(CancellationToken ct)
        => db.Set<AlertRule>().AsNoTracking().Select(x => x.Condition).Distinct().ToListAsync(ct);

    public Task<List<AlertRule>> GetRulesAsync(CancellationToken ct)
        => db.Set<AlertRule>().Include(x => x.Scopes).OrderBy(x => x.Id).ToListAsync(ct);

    public Task<AlertSettings> PeekSettingsAsync(CancellationToken ct)
        => db.Set<AlertSettings>().AsNoTracking().SingleOrDefaultAsync(ct);

    public Task<List<string>> PeekEnabledConditionsAsync(CancellationToken ct)
        => db.Set<AlertRule>().AsNoTracking().Where(x => x.Enabled).Select(x => x.Condition).Distinct().ToListAsync(ct);

    public Task<bool> PeekHasActiveAlertsAsync(CancellationToken ct)
        => db.Set<Alert>().AsNoTracking().AnyAsync(x => x.Status == AlertStatus.Active, ct);

    public Task<List<Alert>> GetActiveAlertsAsync(CancellationToken ct)
        => db.Set<Alert>().Where(x => x.Status == AlertStatus.Active).ToListAsync(ct);

    public void AddAlert(Alert alert) => db.Add(alert);

    public void AddRule(AlertRule rule) => db.Add(rule);
    public void AddEvent(AlertEvent alertEvent) => db.Add(alertEvent);

    public string VersionOf(byte[] rowVersion) => rowVersion is null ? null : Convert.ToBase64String(rowVersion);

    public bool TrySetExpectedVersion(object entity, string version)
    {
        try
        {
            db.Entry(entity).Property("RowVersion").OriginalValue = Convert.FromBase64String(version);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public async Task<int> CancelActiveAsync(long? ruleId, AlertCategory? category, string reason, DateTime now, long? actorId, CancellationToken ct)
    {
        var query = db.Set<Alert>().Where(x => x.Status == AlertStatus.Active);
        if (ruleId != null)
            query = query.Where(x => x.RuleId == ruleId);
        if (category != null)
            query = query.Where(x => x.Category == category);

        var alerts = await query.ToListAsync(ct);
        if (alerts.Count == 0)
            return 0;
        var ids = alerts.Select(x => x.Id).ToList();

        foreach (var alert in alerts)
        {
            alert.Status = AlertStatus.Cancelled;
            alert.ResolvedAtUtc = now;
            alert.UpdatedAtUtc = now;
            db.Add(new AlertEvent { AlertId = alert.Id, RuleId = alert.RuleId, AtUtc = now, Type = AlertEventType.Cancelled, ActorUserId = actorId, Text = reason });
        }

        var pending = await db.Set<AlertOutbox>()
            .Where(x => x.Status == AlertOutboxStatus.Pending && x.AlertId != null && ids.Contains(x.AlertId.Value))
            .ToListAsync(ct);
        foreach (var row in pending)
            row.Status = AlertOutboxStatus.Cancelled;
        return alerts.Count;
    }

    // ---- visibility -------------------------------------------------------------------------------------------------

    /// <summary>Alerts the viewer may see: admin = all; others = rule recipients include Secretary, or Owner when they are the owner (designers and editors: only the latter); an alert of a flow: exactly the people it names.</summary>
    private IQueryable<Alert> Visible(AlertViewer viewer)
    {
        var alerts = db.Set<Alert>().AsNoTracking();
        if (!viewer.CanSeeFinance)
            alerts = alerts.Where(a => a.Category != AlertCategory.Finance);
        if (viewer.IsAdmin)
            return alerts;

        var uid = viewer.UserId;
        var ownOnly = viewer.OwnOnly;
        var rules = db.Set<AlertRule>();
        return alerts.Where(a => (a.Condition == FlowAlerts.Condition && a.OwnerUserIds.Contains("," + uid + ",")) || rules.Any(r => r.Id == a.RuleId
            && ((!ownOnly && (r.Recipients & AlertRecipients.Secretary) != 0)
                || ((r.Recipients & AlertRecipients.Owner) != 0 && (a.OwnerUserId == uid || a.OwnerUserIds.Contains("," + uid + ","))))));
    }

    public async Task<AlertSummaryDto> GetSummaryAsync(AlertViewer viewer, DateTime now, CancellationToken ct)
    {
        var uid = viewer.UserId;
        var states = db.Set<AlertUserState>();
        var rows = await Visible(viewer).Where(a => a.Status == AlertStatus.Active)
            .Select(a => new
            {
                a.Category, a.Priority, a.Escalated,
                Read = states.Any(s => s.AlertId == a.Id && s.UserId == uid && s.ReadAtUtc != null),
                Snoozed = states.Any(s => s.AlertId == a.Id && s.UserId == uid && s.SnoozeUntilUtc > now),
            }).ToListAsync(ct);

        var summary = new AlertSummaryDto
        {
            ActiveCount = rows.Count,
            CriticalCount = rows.Count(x => x.Priority == AlertPriority.Critical),
            ImportantCount = rows.Count(x => x.Priority == AlertPriority.Important),
            EscalatedCount = rows.Count(x => x.Escalated),
            // Same as the master's bell: unread and not currently snoozed. Snoozed alerts stay active.
            UnreadCount = rows.Count(x => !x.Read && !x.Snoozed),
            CategoryCounts = Enum.GetValues<AlertCategory>().ToDictionary(AlertCatalog.CategoryName, c => rows.Count(x => x.Category == c)),
        };
        return summary;
    }

    public async Task<(List<AlertDto> Items, int Total)> ListAsync(AlertViewer viewer, AlertListFilter f, DateTime now, CancellationToken ct)
    {
        var uid = viewer.UserId;
        var states = db.Set<AlertUserState>();
        var q = Visible(viewer);
        q = f.Tab == "history" ? q.Where(a => a.Status != AlertStatus.Active) : q.Where(a => a.Status == AlertStatus.Active);

        if (f.Category != "all" && AlertCatalog.TryParseCategory(f.Category, out var category))
            q = q.Where(a => a.Category == category);
        if (f.Priority != "all" && AlertCatalog.TryParsePriority(f.Priority, out var priority))
            q = q.Where(a => a.Priority == priority);
        if (f.Read == "unread")
            q = q.Where(a => !states.Any(s => s.AlertId == a.Id && s.UserId == uid && s.ReadAtUtc != null));
        else if (f.Read == "read")
            q = q.Where(a => states.Any(s => s.AlertId == a.Id && s.UserId == uid && s.ReadAtUtc != null));
        if (!string.IsNullOrEmpty(f.Search))
        {
            var term = f.Search;
            q = q.Where(a => a.Title.Contains(term) || a.CustomerName.Contains(term) || a.OwnerName.Contains(term) || a.Detail.Contains(term));
        }

        var total = await q.CountAsync(ct);
        var page = await q.OrderByDescending(a => a.Priority).ThenByDescending(a => a.CreatedAtUtc).ThenByDescending(a => a.Id)
            .Skip((f.PageIndex - 1) * f.PageSize).Take(f.PageSize)
            .Select(a => new
            {
                a.Id, a.RuleId, a.Condition, a.Category, a.SourceKind, a.EntityId, a.SourceId, a.Title, a.CustomerName, a.OwnerName,
                a.Priority, a.Status, a.CreatedAtUtc, a.UpdatedAtUtc, a.ResolvedAtUtc, a.AcceptedByName, a.Escalated, a.Detail, a.FamilyId,
                ReadAt = states.Where(s => s.AlertId == a.Id && s.UserId == uid).Select(s => s.ReadAtUtc).FirstOrDefault(),
                SnoozeUntil = states.Where(s => s.AlertId == a.Id && s.UserId == uid).Select(s => s.SnoozeUntilUtc).FirstOrDefault(),
            }).ToListAsync(ct);

        // One batched query for the whole page (no per-row queries).
        var ids = page.Select(x => x.Id).ToList();
        var events = (await db.Set<AlertEvent>().AsNoTracking()
                .Where(e => e.AlertId != null && ids.Contains(e.AlertId.Value))
                .OrderBy(e => e.AtUtc).ThenBy(e => e.Id)
                .Select(e => new { AlertId = e.AlertId.Value, e.AtUtc, e.Type, e.Text }).ToListAsync(ct))
            .ToLookup(e => e.AlertId);

        var items = page.Select(a => new AlertDto
        {
            Id = a.Id, RuleId = a.RuleId, Condition = a.Condition, Category = AlertCatalog.CategoryName(a.Category),
            Kind = AlertMapper.SourceKindName(a.SourceKind), EntityId = a.EntityId, SourceId = a.SourceId, Title = a.Title,
            Customer = a.CustomerName, Owner = a.OwnerName, Priority = AlertCatalog.PriorityName(a.Priority),
            Status = a.Status.ToString().ToLowerInvariant(), CreatedAt = AlertMapper.Utc(a.CreatedAtUtc), UpdatedAt = AlertMapper.Utc(a.UpdatedAtUtc),
            ResolvedAt = AlertMapper.Utc(a.ResolvedAtUtc), IsRead = a.ReadAt != null, AcceptedBy = a.AcceptedByName,
            SnoozeUntil = AlertMapper.Utc(a.SnoozeUntil), Escalated = a.Escalated, Detail = a.Detail, FamilyId = a.FamilyId,
            Events = events[a.Id].Select(e => new AlertEventDto { At = AlertMapper.Utc(e.AtUtc), Type = string.IsNullOrEmpty(e.Text) ? AlertMapper.EventLabel(e.Type) : e.Text }).ToList(),
        }).ToList();
        return (items, total);
    }

    public async Task<AlertReportDto> GetReportAsync(AlertViewer viewer, CancellationToken ct)
    {
        // All authorized records, independent of pagination. Cancelled is never counted as resolved.
        var rows = await Visible(viewer)
            .GroupBy(a => new { a.Category, a.Status })
            .Select(g => new { g.Key.Category, g.Key.Status, Count = g.Count() }).ToListAsync(ct);

        var groups = new (string Title, AlertCategory[] Categories)[]
        {
            ("مالی و مطالبات", [AlertCategory.Finance]),
            ("مدیریت پروژه", [AlertCategory.Project]),
            ("تولید (عکس، فیلم، آلبوم)", [AlertCategory.Photo, AlertCategory.Video, AlertCategory.Album]),
            ("پیگیری مشتریان", [AlertCategory.Track]),
            ("نوبت‌ها و جلسات", [AlertCategory.Schedule]),
        };
        int Sum(AlertCategory[] cs, AlertStatus? st) => rows.Where(r => cs.Contains(r.Category) && (st == null || r.Status == st)).Sum(r => r.Count);

        var resolved = await Visible(viewer).Where(a => a.Status == AlertStatus.Resolved && a.ResolvedAtUtc != null)
            .Select(a => new { a.CreatedAtUtc, Resolved = a.ResolvedAtUtc.Value }).ToListAsync(ct);

        return new AlertReportDto
        {
            PeriodLabel = "تمام سوابق مجاز",
            AvgResolutionHours = resolved.Count == 0 ? null : Math.Round(resolved.Average(x => (x.Resolved - x.CreatedAtUtc).TotalHours), 1),
            EscalatedCount = await Visible(viewer).CountAsync(a => a.Escalated, ct),
            Groups = groups.Select(g => new AlertReportGroupDto
            {
                Title = g.Title, TotalCount = Sum(g.Categories, null), ActiveCount = Sum(g.Categories, AlertStatus.Active),
                ResolvedCount = Sum(g.Categories, AlertStatus.Resolved), CancelledCount = Sum(g.Categories, AlertStatus.Cancelled),
            }).ToList(),
        };
    }

    public async Task<Alert> GetVisibleAlertAsync(long id, AlertViewer viewer, CancellationToken ct)
    {
        var visible = await Visible(viewer).AnyAsync(a => a.Id == id, ct);
        return visible ? await db.Set<Alert>().SingleOrDefaultAsync(a => a.Id == id, ct) : null;
    }

    public async Task<AlertUserState> GetOrAddUserStateAsync(long alertId, long userId, CancellationToken ct)
    {
        var state = await db.Set<AlertUserState>().SingleOrDefaultAsync(s => s.AlertId == alertId && s.UserId == userId, ct);
        if (state != null)
            return state;
        state = new AlertUserState { AlertId = alertId, UserId = userId };
        db.Add(state);
        return state;
    }

    public async Task<List<Studio.Application.Features.Alerts.Notifications.AlertStaff>> GetStaffAsync(CancellationToken ct)
    {
        var rows = await db.Set<UserRole>().AsNoTracking()
            .Where(ur => ur.Active && ur.User.Active && (ur.RoleId == (byte)Roles.Admin || ur.RoleId == (byte)Roles.Secretary
                                                         || ur.RoleId == (byte)Roles.Designer || ur.RoleId == (byte)Roles.Editor))
            .Select(ur => new { ur.Id, ur.UserId, ur.RoleId, ur.User.Mobile }).ToListAsync(ct);
        if (rows.Count == 0)
            return [];
        var ids = rows.Select(r => r.Id).ToList();
        var pages = (await db.Set<Studio.Domain.Entities.Permissions.Permission>().AsNoTracking()
                .Where(p => ids.Contains(p.UserRoleId) && (p.PageId == (short)Pages.AlertCenter || p.PageId == (short)Pages.CustomerBalances))
                .Select(p => new { p.UserRoleId, p.PageId }).ToListAsync(ct))
            .ToLookup(p => p.UserRoleId, p => p.PageId);

        return rows.GroupBy(r => r.UserId).Select(g =>
        {
            var admin = g.Any(r => r.RoleId == (byte)Roles.Admin);
            // Page permissions count for the secretary role only; a designer or editor sees their own work without any.
            var held = g.Where(r => r.RoleId == (byte)Roles.Secretary).SelectMany(r => pages[r.Id]).ToHashSet();
            var office = admin || held.Contains((short)Pages.AlertCenter);
            var worker = g.Any(r => r.RoleId is (byte)Roles.Designer or (byte)Roles.Editor);
            return new Studio.Application.Features.Alerts.Notifications.AlertStaff(
                g.Key, admin, g.First().Mobile?.NormalizeMobile(),
                office || worker, admin || held.Contains((short)Pages.CustomerBalances), OwnOnly: !office);
        }).ToList();
    }

    public async Task<HashSet<string>> GetExistingOutboxKeysAsync(IReadOnlyCollection<string> keys, CancellationToken ct)
        => (await db.Set<AlertOutbox>().AsNoTracking().Where(x => keys.Contains(x.IdempotencyKey)).Select(x => x.IdempotencyKey).ToListAsync(ct)).ToHashSet();

    public void AddOutbox(AlertOutbox row) => db.Add(row);

    public Task<List<AlertOutbox>> GetDueOutboxAsync(DateTime now, int take, CancellationToken ct)
        => db.Set<AlertOutbox>()
            .Where(x => x.Status == AlertOutboxStatus.Pending && x.DueAtUtc <= now && (x.NextAttemptAtUtc == null || x.NextAttemptAtUtc <= now))
            .OrderBy(x => x.Id).Take(take).ToListAsync(ct);

    public async Task<Dictionary<long, Alert>> GetAlertsAsync(IReadOnlyCollection<long> ids, CancellationToken ct)
        => await db.Set<Alert>().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);

    public async Task<Dictionary<long, AlertRule>> GetRulesByIdAsync(IReadOnlyCollection<long> ids, CancellationToken ct)
        => await db.Set<AlertRule>().AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);

    public async Task<Dictionary<(long AlertId, long UserId), AlertUserState>> GetUserStatesAsync(IReadOnlyCollection<long> alertIds, CancellationToken ct)
        => (await db.Set<AlertUserState>().AsNoTracking().Where(x => alertIds.Contains(x.AlertId)).ToListAsync(ct))
            .ToDictionary(x => (x.AlertId, x.UserId));

    public async Task<Dictionary<long, int>> CountSentSinceAsync(DateTime sinceUtc, CancellationToken ct)
        => await db.Set<AlertOutbox>().AsNoTracking().Where(x => x.Status == AlertOutboxStatus.Sent && x.SentAtUtc >= sinceUtc)
            .GroupBy(x => x.UserId).Select(g => new { UserId = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.UserId, x => x.Count, ct);

    public async Task<string> GetTenantHostAsync(CancellationToken ct)
        => await db.Set<Tenant>().AsNoTracking().Where(t => t.Id == db.CurrentTenantId).Select(t => t.DomainName).SingleOrDefaultAsync(ct);

    public async Task<AlertLookupsDto> GetLookupsAsync(CancellationToken ct)
    {
        async Task<List<AlertLookupItemDto>> Items(Categories category) => await db.Set<Item>().AsNoTracking()
            .Where(x => x.CategoryId == (short)category && x.Active)
            .OrderBy(x => x.Priority).ThenBy(x => x.Title)
            .Select(x => new AlertLookupItemDto { Id = x.Id, Title = x.Title }).ToListAsync(ct);

        return new AlertLookupsDto
        {
            Statuses = await db.Set<Studio.Domain.Entities.Projects.ProjectStatus>().AsNoTracking().Where(x => x.Active)
                .OrderBy(x => x.Priority).Select(x => new AlertLookupItemDto { Id = x.Id, Title = x.Title }).ToListAsync(ct),
            ProjectTypes = await Items(Categories.ProjectType),
            TrackTypes = await Items(Categories.TrackType),
            TrackStatuses = [],
            Users = await db.Set<User>().AsNoTracking().Where(x => x.Active)
                .OrderBy(x => x.FirstName).ThenBy(x => x.LastName)
                .Select(x => new AlertLookupItemDto { Id = x.Id, Title = (x.FirstName + " " + x.LastName).Trim() }).ToListAsync(ct),
            Stages = new Dictionary<string, List<AlertLookupItemDto>>
            {
                ["photo"] = await Items(Categories.DesignerSteps),
                ["video"] = await Items(Categories.EditorSteps),
                ["album"] = await Items(Categories.AlbumSteps),
            },
        };
    }

    public async Task<bool> IsTomanAsync(CancellationToken ct)
        => await db.Set<Setting>().AsNoTracking().Where(x => x.Key == SettingKeys.IsToman).Select(x => x.Value).SingleOrDefaultAsync(ct) == "1";
}

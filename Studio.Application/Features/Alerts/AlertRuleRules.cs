using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts;

/// <summary>The five scope id lists of a rule (empty = all eligible records).</summary>
public sealed class AlertScope
{
    public IReadOnlyCollection<long> StageIds { get; init; } = [];
    public IReadOnlyCollection<long> StatusIds { get; init; } = [];
    public IReadOnlyCollection<long> ProjectTypeIds { get; init; } = [];
    public IReadOnlyCollection<long> TrackTypeIds { get; init; } = [];
    public IReadOnlyCollection<long> TrackStatusIds { get; init; } = [];

    public IReadOnlyCollection<long> Of(AlertScopeKind kind) => kind switch
    {
        AlertScopeKind.Stage => StageIds,
        AlertScopeKind.ProjectStatus => StatusIds,
        AlertScopeKind.ProjectType => ProjectTypeIds,
        AlertScopeKind.TrackType => TrackTypeIds,
        AlertScopeKind.TrackStatus => TrackStatusIds,
        _ => [],
    };

    public static AlertScope From(IEnumerable<AlertRuleScope> rows)
    {
        var list = rows.ToList();
        IReadOnlyCollection<long> Pick(AlertScopeKind k) => list.Where(x => x.Kind == k).Select(x => x.ValueId).Distinct().OrderBy(x => x).ToArray();
        return new AlertScope
        {
            StageIds = Pick(AlertScopeKind.Stage),
            StatusIds = Pick(AlertScopeKind.ProjectStatus),
            ProjectTypeIds = Pick(AlertScopeKind.ProjectType),
            TrackTypeIds = Pick(AlertScopeKind.TrackType),
            TrackStatusIds = Pick(AlertScopeKind.TrackStatus),
        };
    }
}

/// <summary>Pure business rules of alert rules: shape validation, specificity rank, overlap/conflict and fingerprint.</summary>
public static class AlertRuleRules
{
    public static readonly AlertScopeKind[] ScopeKinds = Enum.GetValues<AlertScopeKind>();

    /// <summary>
    /// Specificity: 8 for stages + 4 for project statuses + 2 for project types + 2 for track statuses + 1 for track types
    /// (each only when non-empty). The highest rank wins BEFORE any threshold is checked.
    /// </summary>
    public static int Rank(AlertScope s)
        => (s.StageIds.Count > 0 ? 8 : 0) + (s.StatusIds.Count > 0 ? 4 : 0) + (s.ProjectTypeIds.Count > 0 ? 2 : 0)
           + (s.TrackStatusIds.Count > 0 ? 2 : 0) + (s.TrackTypeIds.Count > 0 ? 1 : 0);

    /// <summary>Two scopes overlap when, for every list, one of them is empty (= all) or they share an id.</summary>
    public static bool Overlaps(AlertScope a, AlertScope b)
        => ScopeKinds.All(k =>
        {
            var x = a.Of(k);
            var y = b.Of(k);
            return x.Count == 0 || y.Count == 0 || x.Intersect(y).Any();
        });

    /// <summary>
    /// The enabled rule of the same condition and the same rank whose scope overlaps — an ambiguity that must be refused
    /// rather than resolved by an arbitrary rule id. Null when there is none.
    /// </summary>
    public static AlertRule FindConflict(AlertRule candidate, AlertScope scope, IEnumerable<AlertRule> others)
    {
        if (!candidate.Enabled)
            return null;
        var rank = Rank(scope);
        return others.FirstOrDefault(o => o.Id != candidate.Id && o.Enabled && o.Condition == candidate.Condition
                                          && Rank(AlertScope.From(o.Scopes)) == rank
                                          && Overlaps(scope, AlertScope.From(o.Scopes)));
    }

    /// <summary>
    /// What makes an alert's evidence depend on the rule. If it changes while an alert is active, the alert is cancelled
    /// (not "resolved"): the problem may still exist, it is just no longer this rule's problem.
    /// </summary>
    public static string Fingerprint(AlertRule rule, AlertScope scope)
    {
        var text = string.Join('|', rule.Condition, rule.ThresholdHours, rule.MinDebtAmount?.ToString() ?? "-",
            string.Join(',', ScopeKinds.Select(k => string.Join('.', scope.Of(k).OrderBy(x => x)))));
        // Many selected ids do not fit the column; short ones keep their readable form (alerts that exist compare against it).
        return text.Length <= Alert.FingerprintMaxLength
            ? text
            : "sha256:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
    }

    public sealed record Input(
        string Title, string Condition, string Category, int ThresholdHours, long? MinDebtAmount, AlertScope Scope,
        string Priority, IReadOnlyCollection<string> Recipients, int ReminderHours, int EscalateHours, int CriticalHours,
        bool Enabled);

    /// <summary>Shape and applicability checks that need no database. Returns the first error or null.</summary>
    public static string Validate(Input r, bool isNew)
    {
        if (string.IsNullOrWhiteSpace(r.Title) || r.Title.Trim().Length > AlertRule.TitleMaxLength)
            return "عنوان قانون الزامی است و نباید بیش از ۱۰۰ نویسه باشد";

        var info = AlertCatalog.Find(r.Condition);
        if (info is null)
            return "شرط انتخاب‌شده معتبر نیست";
        if (isNew && info.Legacy)
            return "این شرط قدیمی است و برای قانون جدید قابل انتخاب نیست";
        if (!AlertCatalog.TryParseCategory(r.Category, out var category) || category != info.Category)
            return "دسته‌بندی با شرط انتخاب‌شده هم‌خوانی ندارد";
        if (!AlertCatalog.TryParsePriority(r.Priority, out _))
            return "اولویت معتبر نیست";

        if (r.ThresholdHours is < 0 or > AlertRule.MaxThresholdHours)
            return "آستانه زمانی باید بین ۰ تا ۸۷۶۰ ساعت باشد";
        if (!info.TimeBased && r.ThresholdHours != 0)
            return "این شرط آستانه زمانی ندارد";
        if (info.PositiveThreshold && r.ThresholdHours <= 0)
            return "برای شرط «نزدیک موعد» آستانه باید بزرگ‌تر از صفر باشد";

        if (info.Money)
        {
            if (r.MinDebtAmount is null or < 0)
                return "حداقل مبلغ بدهی باید عددی صفر یا بیشتر باشد";
        }
        else if (r.MinDebtAmount is not null)
            return "حداقل مبلغ فقط برای شرط‌های مالی معتبر است";

        if (r.Scope.StageIds.Count > 0 && !info.StageFilter)
            return "فیلتر مرحله برای این شرط قابل استفاده نیست";
        if ((r.Scope.StatusIds.Count > 0 || r.Scope.ProjectTypeIds.Count > 0) && !info.ProjectFilters)
            return "فیلتر وضعیت یا نوع پروژه برای این شرط قابل استفاده نیست";
        if ((r.Scope.TrackTypeIds.Count > 0 || r.Scope.TrackStatusIds.Count > 0) && !info.TrackFilters)
            return "فیلتر نوع یا وضعیت پیگیری برای این شرط قابل استفاده نیست";
        if (info.StatusRequired && r.Scope.StatusIds.Count == 0)
            return "برای این شرط باید دست‌کم یک وضعیت پروژه انتخاب شود";
        // Ready-made rules wait for the manager's choice, so a rule without it may be stored, only not switched on.
        if (r.Enabled && info.TypeRequired && r.Scope.ProjectTypeIds.Count == 0)
            return "برای روشن کردن این هشدار، دست‌کم یک نوع پروژه را انتخاب کنید";
        if (r.Enabled && info.StageRequired && r.Scope.StageIds.Count == 0)
            return "برای روشن کردن این هشدار، مرحلهٔ «آمادهٔ تحویل» را انتخاب کنید";
        foreach (var kind in ScopeKinds)
            if (r.Scope.Of(kind).Any(x => x <= 0))
                return "شناسه انتخاب‌شده در فیلترها معتبر نیست";

        if (ParseRecipients(r.Recipients) == AlertRecipients.None)
            return "دست‌کم یک گیرنده معتبر انتخاب کنید";
        foreach (var h in new[] { r.ReminderHours, r.EscalateHours, r.CriticalHours })
            if (h is < 0 or > AlertRule.MaxThresholdHours)
                return "زمان یادآوری، ارجاع و بحرانی شدن باید بین ۰ تا ۸۷۶۰ ساعت باشد";

        if (r.Enabled && !info.Supported)
            return info.UnsupportedReason;
        return null;
    }

    /// <summary>Wire names (<c>Admin</c>, <c>Secretary</c>, <c>Owner</c>) → flags. Any unknown name yields <c>None</c>.</summary>
    public static AlertRecipients ParseRecipients(IEnumerable<string> names)
    {
        var result = AlertRecipients.None;
        if (names is null)
            return result;
        foreach (var n in names)
        {
            if (!Enum.TryParse<AlertRecipients>(n, true, out var flag) || flag == AlertRecipients.None || !Enum.IsDefined(flag))
                return AlertRecipients.None;
            result |= flag;
        }
        return result;
    }

    public static string[] RecipientNames(AlertRecipients flags)
        => new[] { AlertRecipients.Admin, AlertRecipients.Secretary, AlertRecipients.Owner }
            .Where(f => flags.HasFlag(f)).Select(f => f.ToString()).ToArray();
}

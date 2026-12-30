using Studio.Domain.Entities.Alerts;

namespace Studio.Application.Features.Alerts;

/// <summary>A fact together with the rule that governs it.</summary>
public sealed record AlertMatch(AlertFact Fact, AlertRule Rule, bool ThresholdReached);

/// <summary>
/// Pure decision logic: which rule governs a record and whether its threshold is reached. No database, no clock of its own.
/// </summary>
public static class AlertEvaluator
{
    /// <summary>Scope check: an empty list means "all"; a non-empty list must contain the record's value (no value never matches).</summary>
    public static bool InScope(AlertScope scope, AlertFact f)
        => (scope.StageIds.Count == 0 || (f.StageId is { } st && scope.StageIds.Contains(st)))
           && (scope.StatusIds.Count == 0 || (f.StatusId is { } s && scope.StatusIds.Contains(s)))
           && (scope.ProjectTypeIds.Count == 0 || f.ProjectTypeIds.Any(scope.ProjectTypeIds.Contains))
           && (scope.TrackTypeIds.Count == 0 || (f.TrackTypeId is { } tt && scope.TrackTypeIds.Contains(tt)))
           && (scope.TrackStatusIds.Count == 0 || (f.TrackStatusId is { } ts && scope.TrackStatusIds.Contains(ts)));

    /// <summary>
    /// The governing rule: highest specificity among the enabled rules of the condition whose scope contains the record,
    /// chosen BEFORE any threshold is looked at (an explicit stage rule overrides a general one even if its longer
    /// threshold is not reached). Two rules tied at the top rank are ambiguous: neither wins (null) — the save-time
    /// overlap check normally prevents this.
    /// </summary>
    public static AlertRule SelectRule(AlertFact fact, IReadOnlyList<(AlertRule Rule, AlertScope Scope)> rules)
    {
        var candidates = rules.Where(r => r.Rule.Enabled && r.Rule.Condition == fact.Condition && InScope(r.Scope, fact))
            .Select(r => (r.Rule, Rank: AlertRuleRules.Rank(r.Scope)))
            .OrderByDescending(r => r.Rank).ToList();
        if (candidates.Count == 0)
            return null;
        if (candidates.Count > 1 && candidates[0].Rank == candidates[1].Rank)
            return null;
        return candidates[0].Rule;
    }

    /// <summary>
    /// Threshold test (UTC). Inclusive: <c>elapsed ≥ threshold</c>. Near-due (positive threshold conditions):
    /// <c>0 &lt; remaining ≤ threshold</c>. Non-time conditions have no clock. Money: <c>amount ≥ minimum</c> and positive.
    /// Day-based conditions: «near» = from N hours before the day until that day ends, «past» = N hours after it ended.
    /// An unknown reference instant never matches (no fabricated timestamps).
    /// </summary>
    public static bool ThresholdReached(AlertRule rule, AlertFact fact, DateTime nowUtc)
    {
        var info = AlertCatalog.Find(rule.Condition);
        if (info is null || !info.Supported)
            return false;

        if (info.Money && !(fact.Amount is > 0 && fact.Amount >= (rule.MinDebtAmount ?? 0)))
            return false;
        if (!info.TimeBased)
            return true;
        if (fact.ReferenceUtc is not { } reference)
            return false;

        if (info.DayBased)
        {
            var dayEnd = reference.AddDays(1); // no DST in Tehran since 2022
            return info.PositiveThreshold
                ? nowUtc >= reference.AddHours(-rule.ThresholdHours) && nowUtc < dayEnd
                : nowUtc - dayEnd >= TimeSpan.FromHours(rule.ThresholdHours);
        }
        if (info.PositiveThreshold)
        {
            var remaining = reference - nowUtc;
            return remaining > TimeSpan.Zero && remaining <= TimeSpan.FromHours(rule.ThresholdHours);
        }
        return nowUtc - reference >= TimeSpan.FromHours(rule.ThresholdHours);
    }

    public static string FormatDuration(TimeSpan span)
    {
        var hours = (long)Math.Floor(Math.Max(0, span.TotalHours));
        return hours >= 24 && hours % 24 == 0 ? $"{hours / 24} روز" : hours >= 24 ? $"{hours / 24} روز و {hours % 24} ساعت" : $"{hours} ساعت";
    }

    /// <summary>«۲ روز تا تحویل مانده است» / «تحویل امروز است» / «۳ روز از تحویل گذشته است», counted in studio days.</summary>
    public static string DayText(string label, DateTime dayStartUtc, DateTime nowUtc)
    {
        var days = (AlertTime.ToTehran(dayStartUtc).Date - AlertTime.ToTehran(nowUtc).Date).Days;
        return days switch
        {
            0 => $"{label} امروز است",
            1 => $"{label} فردا است",
            > 1 => $"{days} روز تا {label} مانده است",
            _ => $"{-days} روز از {label} گذشته است",
        };
    }

    /// <summary>Plain Persian detail with the concrete amount / time / threshold (no HTML).</summary>
    public static string BuildDetail(AlertRule rule, AlertFact fact, DateTime nowUtc, string currency)
    {
        var info = AlertCatalog.Find(rule.Condition);
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(fact.Context))
            parts.Add(fact.Context);
        if (info.Money && fact.Amount is { } amount)
            parts.Add($"مانده بدهی: {decimal.Truncate(amount):N0} {currency}");
        else if (fact.Amount is { } value)
            parts.Add($"مبلغ: {decimal.Truncate(value):N0} {currency}");
        if (fact.ReferenceUtc is { } day && info.DayBased)
            parts.Add(DayText(fact.DayLabel, day, nowUtc));
        else if (fact.ReferenceUtc is { } reference && info.TimeBased)
        {
            parts.Add(info.PositiveThreshold
                ? $"زمان باقی‌مانده: {FormatDuration(reference - nowUtc)}"
                : $"زمان گذشته: {FormatDuration(nowUtc - reference)}");
            if (rule.ThresholdHours > 0) // «همان موقع» has no limit to show
                parts.Add($"حد قانون: {FormatDuration(TimeSpan.FromHours(rule.ThresholdHours))}");
        }
        var text = string.Join(" | ", parts);
        return text.Length <= Alert.DetailMaxLength ? text : text[..Alert.DetailMaxLength];
    }
}

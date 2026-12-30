using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts;

/// <summary>
/// One source record that satisfies the NON-threshold part of a condition (open case, positive debt, known entry time…),
/// read from the authoritative tables. The threshold is applied later by <see cref="AlertEvaluator"/>. Instants are UTC.
/// </summary>
public sealed class AlertFact
{
    public string Condition { get; init; }
    public AlertSourceKind SourceKind { get; init; }
    /// <summary>Project id for project alerts, family id for debt, track id, schedule id.</summary>
    public long EntityId { get; init; }
    public long SourceId { get; init; }
    /// <summary>Re-entry discriminator (status/stage + entry instant, latest project id…); <c>"0"</c> when not applicable.</summary>
    public string Occurrence { get; init; } = "0";
    public long? FamilyId { get; init; }
    public string Customer { get; init; }
    public long? OwnerId { get; init; }
    /// <summary>Everybody the source belongs to when there is more than one; <see cref="OwnerId"/> is then null.</summary>
    public IReadOnlyCollection<long> OwnerIds { get; init; } = [];
    public string OwnerName { get; init; }

    // Scope attributes (what rule scopes are matched against).
    public long? StatusId { get; init; }
    public long? StageId { get; init; }
    public IReadOnlyCollection<long> ProjectTypeIds { get; init; } = [];
    public long? TrackTypeId { get; init; }
    public long? TrackStatusId { get; init; }

    /// <summary>The instant the condition's clock refers to: entry / last action / due / start / registration. Null = no clock.
    /// Day-based conditions: the START of the calendar day in Tehran.</summary>
    public DateTime? ReferenceUtc { get; init; }
    /// <summary>Net debt in the tenant's canonical unit (money conditions), or the amount of a cheque.</summary>
    public decimal? Amount { get; init; }
    /// <summary>What the calendar day of a day-based condition is («تحویل», «سررسید», «تایم»).</summary>
    public string DayLabel { get; init; }
    /// <summary>Plain-text context shown in the alert (status/stage title, …); never HTML.</summary>
    public string Context { get; init; }

    public string Key => Compose(Condition, SourceKind, SourceId, Occurrence);

    public static string Compose(string condition, AlertSourceKind kind, long sourceId, string occurrence)
        => $"{condition}|{(byte)kind}|{sourceId}|{occurrence}";
}

/// <summary>The outcome of reading one condition. A failed read is "unknown": its alerts must be left untouched.</summary>
public sealed record AlertFactResult(IReadOnlyList<AlertFact> Facts, bool Failed)
{
    public static AlertFactResult Ok(IReadOnlyList<AlertFact> facts) => new(facts, false);
    public static AlertFactResult Unknown { get; } = new([], true);
}

/// <summary>Set-based, tenant-scoped reads of the authoritative sources (implemented in persistence).</summary>
public interface IAlertSourceReader
{
    /// <summary>
    /// Reads the facts of the given (supported) conditions for the CURRENT tenant scope. A condition whose source throws or
    /// is incomplete is reported as <see cref="AlertFactResult.Unknown"/>; it never becomes an empty (= "all resolved") result.
    /// </summary>
    Task<IReadOnlyDictionary<string, AlertFactResult>> ReadAsync(IReadOnlyCollection<string> conditions, DateTime nowUtc, CancellationToken ct);
}

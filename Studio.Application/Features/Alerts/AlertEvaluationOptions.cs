using System.ComponentModel.DataAnnotations;

namespace Studio.Application.Features.Alerts;

/// <summary>Section <c>AlertEvaluation</c>. The worker is on by default; the sweep interval is the safety net behind event-triggered runs.</summary>
public sealed class AlertEvaluationOptions
{
    public const string SectionName = "AlertEvaluation";

    public bool Enabled { get; set; } = true;

    /// <summary>Minutes between full sweeps of all active tenants (5–15 recommended).</summary>
    [Range(1, 60)]
    public int IntervalMinutes { get; set; } = 5;
}

/// <summary>
/// "Something that may change an alert changed for this tenant": a cheap hint consumed by the worker (never evaluated inside
/// the request that caused it). The periodic sweep makes a lost hint harmless.
/// </summary>
public interface IAlertEvaluationSignal
{
    void MarkDirty(int tenantId);
}

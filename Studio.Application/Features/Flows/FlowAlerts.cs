using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Flows;

/// <summary>
/// The alerts of the flows inside the Alert Center. They come from an event, not from a rule: no rule row
/// (<c>RuleId</c> 0), seen by the managers and exactly the people in <c>OwnerUserIds</c>, never evaluated again, and closed when
/// somebody accepts them, when the flow is undone, or after <see cref="KeepDays"/> days.
/// </summary>
public static class FlowAlerts
{
    public const string Condition = "flow";
    public const int KeepDays = 14;

    public static bool Is(Alert alert) => alert.Condition == Condition;
    public static string Occurrence(long runId) => $"run-{runId}";

    public static void Close(Alert alert, AlertStatus status, DateTime nowUtc)
        => (alert.Status, alert.ResolvedAtUtc, alert.UpdatedAtUtc) = (status, nowUtc, nowUtc);
}

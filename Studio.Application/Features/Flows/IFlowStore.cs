using Studio.Domain.Entities.Flows;

namespace Studio.Application.Features.Flows;

/// <summary>Told after a save that recorded something for the flows, so the worker does not wait for its next round.</summary>
public interface IFlowSignal
{
    void Wake();
}

/// <summary>
/// Per scope. While a flow is running its own changes are not recorded, so one flow never sets off another (and never itself).
/// </summary>
public sealed class FlowScope(IFlowSignal signal = null)
{
    public bool Running { get; set; }
    public void Wake() => signal?.Wake();
}

/// <summary>Persistence port of the flows. Shares the unit of work's context; the caller saves.</summary>
public interface IFlowStore
{
    /// <summary>All flows of the studio with their actions, oldest first (untracked).</summary>
    Task<List<Flow>> ListAsync(bool enabledOnly, CancellationToken ct);
    /// <summary>One flow with its actions, tracked.</summary>
    Task<Flow> GetAsync(long id, CancellationToken ct);
    void Add(Flow flow);
    void Remove(Flow flow);

    /// <summary>Events waiting in all studios, oldest first.</summary>
    Task<List<(long Id, int TenantId)>> DueAsync(DateTime nowUtc, int take, CancellationToken ct);
    Task<FlowEvent> GetEventAsync(long id, CancellationToken ct);
    void Remove(FlowEvent flowEvent);
    /// <summary>Counts a failed attempt and puts the event off. Written at once.</summary>
    Task PostponeAsync(long eventId, DateTime nextUtc, CancellationToken ct);
    /// <summary>Removes events that were given up long ago.</summary>
    Task CleanUpAsync(DateTime beforeUtc, CancellationToken ct);

    void Add(FlowRun run);
    /// <summary>Runs that were not undone, newest first, tracked.</summary>
    Task<List<FlowRun>> OpenRunsAsync(long? projectId, long? scheduleId, CancellationToken ct);
    Task<FlowRun> GetRunAsync(long id, CancellationToken ct);
    /// <summary>The family (and project code) each run is about, for the SMS queue.</summary>
    Task<Dictionary<long, string>> RunLabelsAsync(IReadOnlyCollection<long> runIds, CancellationToken ct);
    Task<(List<FlowRunDto> Items, int Total)> HistoryAsync(FlowHistoryQuery query, CancellationToken ct);
    /// <summary>Number of runs since a moment and the last run, by flow.</summary>
    Task<Dictionary<long, (int Count, DateTime Last)>> RunCountsAsync(DateTime sinceUtc, CancellationToken ct);

    /// <summary>Whether the SMS of this action already went out for the project (or appointment), or is waiting to.</summary>
    Task<bool> SmsExistsAsync(long actionId, long? projectId, long? scheduleId, bool waitingOnly, CancellationToken ct);
    /// <summary>The waiting SMS of these runs, tracked.</summary>
    Task<List<Domain.Entities.NotificationSchedule>> WaitingSmsAsync(IReadOnlyCollection<long> runIds, CancellationToken ct);
    /// <summary>The active alerts made by these runs, tracked.</summary>
    Task<List<Domain.Entities.Alerts.Alert>> ActiveAlertsAsync(IReadOnlyCollection<long> runIds, CancellationToken ct);
}

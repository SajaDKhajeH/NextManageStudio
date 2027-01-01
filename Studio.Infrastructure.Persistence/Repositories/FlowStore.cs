using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.Flows;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Flows;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IFlowStore"/>
/// <remarks>Shares the scope's <see cref="StudioDbContext"/>: tenant filters apply except where an event is looked for in all studios.</remarks>
public sealed class FlowStore(StudioDbContext db) : IFlowStore
{
    public Task<List<Flow>> ListAsync(bool enabledOnly, CancellationToken ct)
        => db.Set<Flow>().AsNoTracking().Include(x => x.Actions).Where(x => !enabledOnly || x.Enabled).OrderBy(x => x.Id).ToListAsync(ct);

    public Task<Flow> GetAsync(long id, CancellationToken ct) => db.Set<Flow>().Include(x => x.Actions).SingleOrDefaultAsync(x => x.Id == id, ct);
    public void Add(Flow flow) => db.Add(flow);

    public void Remove(Flow flow)
    {
        // Not Remove(): the soft delete would still cascade to the actions that queued SMS and the history point to.
        flow.Enabled = false;
        flow.Deleted = true;
        flow.DeletedTime = DateTime.Now;
    }

    public async Task<List<(long Id, int TenantId)>> DueAsync(DateTime nowUtc, int take, CancellationToken ct)
        => (await db.Set<FlowEvent>().IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.Attempts < FlowEvent.MaxAttempts && (x.NextAttemptAtUtc == null || x.NextAttemptAtUtc <= nowUtc))
                .OrderBy(x => x.Id).Take(take).Select(x => new { x.Id, x.TenantId }).ToListAsync(ct))
            .Select(x => (x.Id, x.TenantId)).ToList();

    public Task<FlowEvent> GetEventAsync(long id, CancellationToken ct) => db.Set<FlowEvent>().SingleOrDefaultAsync(x => x.Id == id, ct);
    public void Remove(FlowEvent flowEvent) => db.Remove(flowEvent);

    public Task PostponeAsync(long eventId, DateTime nextUtc, CancellationToken ct)
        => db.Set<FlowEvent>().Where(x => x.Id == eventId)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.Attempts, e => e.Attempts + 1).SetProperty(e => e.NextAttemptAtUtc, nextUtc), ct);

    public Task CleanUpAsync(DateTime beforeUtc, CancellationToken ct)
        => db.Set<FlowEvent>().IgnoreQueryFilters().Where(x => x.Attempts >= FlowEvent.MaxAttempts && x.AtUtc < beforeUtc).ExecuteDeleteAsync(ct);

    public void Add(FlowRun run) => db.Add(run);

    public Task<List<FlowRun>> OpenRunsAsync(long? projectId, long? scheduleId, CancellationToken ct)
        => db.Set<FlowRun>().Where(x => x.State != FlowRunState.Undone
                && (projectId == null || x.ProjectId == projectId) && (scheduleId == null || x.ScheduleId == scheduleId))
            .OrderByDescending(x => x.Id).ToListAsync(ct);

    public Task<FlowRun> GetRunAsync(long id, CancellationToken ct) => db.Set<FlowRun>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<Dictionary<long, string>> RunLabelsAsync(IReadOnlyCollection<long> runIds, CancellationToken ct)
    {
        if (runIds.Count == 0)
            return [];
        var rows = await (from run in db.Set<FlowRun>().AsNoTracking().Where(x => runIds.Contains(x.Id))
                          join p in db.Set<Project>() on run.ProjectId equals p.Id into projects
                          from project in projects.DefaultIfEmpty()
                          join s in db.Set<Schedule>() on run.ScheduleId equals s.Id into schedules
                          from schedule in schedules.DefaultIfEmpty()
                          select new { run.Id, project.Code, Family = project.Family.Title ?? schedule.Family.Title }).ToListAsync(ct);
        return rows.ToDictionary(x => x.Id, x => string.IsNullOrEmpty(x.Code) ? x.Family : $"{x.Family}-{x.Code}");
    }

    public async Task<(List<FlowRunDto> Items, int Total)> HistoryAsync(FlowHistoryQuery query, CancellationToken ct)
    {
        var rows = from run in db.Set<FlowRun>().AsNoTracking()
                   join p in db.Set<Project>().IgnoreQueryFilters().Where(x => x.TenantId == db.CurrentTenantId) on run.ProjectId equals p.Id into projects
                   from project in projects.DefaultIfEmpty()
                   join s in db.Set<Schedule>().IgnoreQueryFilters().Where(x => x.TenantId == db.CurrentTenantId) on run.ScheduleId equals s.Id into schedules
                   from schedule in schedules.DefaultIfEmpty()
                   select new { run, Code = project.Code, Family = project.Family.Title ?? schedule.Family.Title, FamilyId = (long?)project.FamilyId ?? (long?)schedule.FamilyId, schedule.Date };
        if (query.FlowId != null)
            rows = rows.Where(x => x.run.FlowId == query.FlowId);
        if (query.State != null)
            rows = rows.Where(x => x.run.State == query.State);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(x => x.Family.Contains(term) || x.Code == term);
        }
        var total = await rows.CountAsync(ct);
        var page = await rows.OrderByDescending(x => x.run.Id).Skip(query.PageIndex * query.PageSize).Take(query.PageSize).ToListAsync(ct);

        var userIds = page.Where(x => x.run.ById != null).Select(x => x.run.ById.Value).Distinct().ToList();
        var names = await db.Set<User>().IgnoreQueryFilters().AsNoTracking().Where(x => userIds.Contains(x.Id) && x.TenantId == db.CurrentTenantId)
            .ToDictionaryAsync(x => x.Id, x => (x.FirstName + " " + x.LastName).Trim(), ct);
        return (page.Select(x => new FlowRunDto
        {
            Id = x.run.Id, FlowTitle = x.run.FlowTitle, Reason = x.run.Reason, State = x.run.State, AtUtc = DateTime.SpecifyKind(x.run.AtUtc, DateTimeKind.Utc),
            UndoneAtUtc = x.run.UndoneAtUtc is { } undone ? DateTime.SpecifyKind(undone, DateTimeKind.Utc) : null,
            By = x.run.ById is { } by ? names.GetValueOrDefault(by) : null, Family = x.Family, FamilyId = x.FamilyId, ProjectId = x.run.ProjectId, ProjectCode = x.Code, ScheduleDate = x.Date,
            Results = x.run.Results.Select(r => new FlowRunResultDto(r.Kind, r.Done, r.Text)).ToList()
        }).ToList(), total);
    }

    public async Task<Dictionary<long, (int Count, DateTime Last)>> RunCountsAsync(DateTime sinceUtc, CancellationToken ct)
        => (await db.Set<FlowRun>().AsNoTracking().GroupBy(x => x.FlowId)
                .Select(g => new { g.Key, Count = g.Count(x => x.AtUtc >= sinceUtc), Last = g.Max(x => x.AtUtc) }).ToListAsync(ct))
            .ToDictionary(x => x.Key, x => (x.Count, x.Last));

    public Task<bool> SmsExistsAsync(long actionId, long? projectId, long? scheduleId, bool waitingOnly, CancellationToken ct)
        => db.Set<NotificationSchedule>().AnyAsync(x => x.FlowActionId == actionId && !x.Canceled && (!waitingOnly || x.SentAt == null)
            && (x.EntityName == nameof(Project) && x.EntityId == projectId
                || x.EntityName == nameof(FlowRun) && db.Set<FlowRun>().Any(r => r.Id == x.EntityId
                    && (projectId != null ? r.ProjectId == projectId : r.ScheduleId == scheduleId))), ct);

    public Task<List<NotificationSchedule>> WaitingSmsAsync(IReadOnlyCollection<long> runIds, CancellationToken ct)
        => db.Set<NotificationSchedule>().Where(x => x.EntityName == nameof(FlowRun) && runIds.Contains(x.EntityId) && x.SentAt == null && !x.Canceled).ToListAsync(ct);

    public Task<List<Alert>> ActiveAlertsAsync(IReadOnlyCollection<long> runIds, CancellationToken ct)
    {
        var keys = runIds.Select(FlowAlerts.Occurrence).ToList();
        return db.Set<Alert>().Where(x => x.Status == AlertStatus.Active && x.Condition == FlowAlerts.Condition && keys.Contains(x.OccurrenceKey)).ToListAsync(ct);
    }
}

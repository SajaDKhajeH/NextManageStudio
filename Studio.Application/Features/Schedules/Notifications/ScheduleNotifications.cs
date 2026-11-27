using Studio.Application.Features.NotificationTemplates;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Schedules.Notifications;

public sealed class ScheduleNotifications(IStudioUnitOfWork uow) : IScheduleNotifications
{
    private readonly Dictionary<Guid, Staging> staged = new();

    public async Task<IReadOnlyList<ScheduleNotificationSnapshot>> CaptureSchedulesAsync(
        IReadOnlyCollection<long> scheduleIds, CancellationToken ct)
    {
        if (scheduleIds.Count == 0)
            return [];
        // Value projection captured before mutation; no dependency on whether the booking has a project.
        var rows = await uow.Schedules.AsNoTracking().Where(x => scheduleIds.Contains(x.Id)).Select(x => new
        {
            x.Id, x.TenantId, x.FamilyId, x.PhotoTopicId, x.Date, x.Time, x.IsCanceled, x.RequiredGetDeposit,
            Balance = x.Transactions.Where(t => !t.Deleted && t.TenantId == x.TenantId
                && t.PayRegard == PayRegards.ScheduleDeposit).Sum(t => (decimal?)t.BesPrice) ?? 0,
            Topic = x.PhotoTopic.Title, Family = x.Family.Title
        }).ToListAsync(ct);
        return rows.Select(x => new ScheduleNotificationSnapshot(x.Id, x.TenantId, x.FamilyId, x.PhotoTopicId,
            x.Date, x.Time, x.IsCanceled ? ScheduleBookingState.Canceled
                : !x.RequiredGetDeposit || x.Balance > 0 ? ScheduleBookingState.Confirmed : ScheduleBookingState.Reserved,
            x.Topic ?? "", x.Family ?? "", x.Balance, x.RequiredGetDeposit)).ToArray();
    }

    public async Task StageAsync(IReadOnlyList<ScheduleNotificationSnapshot> before,
        IReadOnlyList<ScheduleNotificationSnapshot> after, Guid operationId, CancellationToken ct)
    {
        if (staged.ContainsKey(operationId))
            return;
        var oldById = before.ToDictionary(x => x.ScheduleId);
        var newById = after.ToDictionary(x => x.ScheduleId);
        if (before.Count == after.Count && before.All(old => newById.TryGetValue(old.ScheduleId, out var current)
            && ScheduleNotificationPlan.SameValues(old, current)))
            return;
        var ids = before.Concat(after).Select(x => x.ScheduleId).Distinct().ToArray();
        if (ids.Length == 0)
            return;
        if (ids.Any(x => x <= 0))
            throw new InvalidOperationException("Persist Schedule identities inside the transaction before staging work.");
        var rows = await uow.NotificationSchedules.Where(x => x.EntityName == nameof(Schedule)
            && ids.Contains(x.EntityId) && ScheduleNotificationPlan.BroadcastKeys.Contains(x.Template.Key)).ToListAsync(ct);
        var staging = new Staging(rows.Select(x => new OriginalCancellation(x, x.Canceled, x.CanceledById,
            x.CanceledTime, x.CancelDesc)).ToArray());
        staged.Add(operationId, staging);
        try
        {
            var changedIds = before.Where(old => !rows.Any(row => row.EntityId == old.ScheduleId && row.OperationId == operationId)
                && (!newById.TryGetValue(old.ScheduleId, out var current) || !ScheduleNotificationPlan.SameValues(old, current)))
                .Select(x => x.ScheduleId).ToHashSet();
            var obsoleteQueueIds = rows.Where(x => changedIds.Contains(x.EntityId) && x.OperationId != operationId)
                .Select(x => x.Id).ToArray();
            var obsoleteNotifications = await uow.Notifications.Where(x => x.NotificationScheduleId != null
                && obsoleteQueueIds.Contains(x.NotificationScheduleId.Value) && x.SentTime == null && !x.Canceled).ToListAsync(ct);
            foreach (var notification in obsoleteNotifications)
            {
                staging.Notifications.Add((notification, notification.CanceledById, notification.CanceledTime));
                notification.Canceled = true;
                notification.CanceledById = Studio.Application.Constants.SeedConstants.AdminId;
                notification.CanceledTime = DateTime.UtcNow;
            }
            var templatesBySchedule = await uow.ResolveScheduleNotificationTemplatesAsync(ScheduleNotificationPlan.BroadcastKeys,
                after.ToDictionary(x => x.ScheduleId, x => x.PhotoTopicId), ct);
            foreach (var id in ids)
            {
                oldById.TryGetValue(id, out var oldSchedule);
                newById.TryGetValue(id, out var newSchedule);
                IReadOnlyDictionary<string, NotificationTemplate> templates = newSchedule == null
                    ? new Dictionary<string, NotificationTemplate>() : templatesBySchedule[id];
                var added = ScheduleNotificationPlan.Apply(oldSchedule, newSchedule, templates, rows, operationId, DateTime.Now);
                staging.Added.AddRange(added);
                uow.NotificationSchedules.AddRange(added);
            }
        }
        catch
        {
            DiscardOperation(operationId);
            throw;
        }
    }

    public void DiscardOperation(Guid operationId)
    {
        if (!staged.Remove(operationId, out var staging))
            return;
        uow.NotificationSchedules.RemoveRange(staging.Added);
        foreach (var original in staging.Notifications)
        {
            original.Row.Canceled = false;
            original.Row.CanceledById = original.ById;
            original.Row.CanceledTime = original.At;
        }
        foreach (var original in staging.Originals)
        {
            original.Row.Canceled = original.Canceled;
            original.Row.CanceledById = original.ById;
            original.Row.CanceledTime = original.At;
            original.Row.CancelDesc = original.Description;
        }
    }

    private sealed record OriginalCancellation(NotificationSchedule Row, bool Canceled, long? ById, DateTime? At, string Description);
    private sealed class Staging(OriginalCancellation[] originals)
    {
        public OriginalCancellation[] Originals { get; } = originals;
        public List<NotificationSchedule> Added { get; } = [];
        public List<(Domain.Entities.Notification Row, long? ById, DateTime? At)> Notifications { get; } = [];
    }
}

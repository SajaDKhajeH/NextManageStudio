using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Flows;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Flows;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Records what may start or undo a flow, in the save of the change itself, whichever handler made it (boards, online payment,
/// cheques, website, automatic cancellation). Data capture only, like <see cref="ProductionTransitionInterceptor"/>; the
/// decisions are in <see cref="FlowProcessor"/>. Nothing is recorded while no flow of the studio is on, or by a flow itself.
/// </summary>
public sealed class FlowEventInterceptor(ICurrentUserService currentUserService, FlowScope scope) : SaveChangesInterceptor
{
    private bool _recorded;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (!scope.Running && eventData.Context is StudioDbContext { CurrentTenantId: > 0 } db)
        {
            var events = Collect(db);
            var refunded = Refunded(db);
            if ((events.Count > 0 || refunded.Count > 0)
                && await db.Set<Flow>().AsNoTracking().AnyAsync(x => x.Enabled, cancellationToken))
            {
                if (refunded.Count > 0)
                    events.AddRange((await db.Set<Transaction>().AsNoTracking()
                            .Where(x => refunded.Contains(x.Id) && x.ScheduleId != null && x.PayRegard == PayRegards.ScheduleDeposit)
                            .Select(x => x.ScheduleId.Value).Distinct().ToListAsync(cancellationToken))
                        .Select(x => New(FlowEventKind.DepositChanged, schedule: x)));
                if (events.Count > 0)
                {
                    // TenantIntegrityInterceptor has already run for this save.
                    events.ForEach(x => x.TenantId = db.CurrentTenantId);
                    db.Set<FlowEvent>().AddRange(events);
                    _recorded = true;
                }
            }
        }
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (_recorded)
            scope.Wake();
        _recorded = false;
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _recorded = false;
        return Task.CompletedTask;
    }

    private List<FlowEvent> Collect(StudioDbContext db)
    {
        var events = new List<FlowEvent>();
        foreach (var entry in db.ChangeTracker.Entries<Project>().Where(IsWritten).ToList())
        {
            if (entry.Entity.Deleted)
                continue;
            Track(events, entry, FlowEventKind.StepChanged, ProjectWorkKind.Photo, nameof(Project.DesignerStepId));
            Track(events, entry, FlowEventKind.StepChanged, ProjectWorkKind.Video, nameof(Project.EditorStepId));
            Track(events, entry, FlowEventKind.StepChanged, ProjectWorkKind.Album, nameof(Project.AlbumDesignerStepId));
            Track(events, entry, FlowEventKind.StatusChanged, null, nameof(Project.StatusId));
        }

        // Switching a work off may leave only finished ones.
        var times = db.ChangeTracker.Entries<ProjectTime>()
            .Where(x => x.State == EntityState.Deleted || x.State == EntityState.Modified
                && (x.Property(t => t.PhotosActive).IsModified || x.Property(t => t.VideosActive).IsModified || x.Property(t => t.AlbumActive).IsModified));
        foreach (var projectId in times.Select(x => x.Entity.ProjectId).Where(x => x > 0).Distinct().ToList())
            events.Add(New(FlowEventKind.WorkChanged, project: projectId));

        foreach (var entry in db.ChangeTracker.Entries<Schedule>().Where(x => x.State == EntityState.Modified).ToList())
        {
            var canceled = entry.Property(x => x.IsCanceled);
            if (canceled.IsModified && canceled.OriginalValue != canceled.CurrentValue)
                events.Add(New(canceled.CurrentValue ? FlowEventKind.ScheduleCanceled : FlowEventKind.ScheduleRestored, schedule: entry.Entity.Id));
        }

        var deposits = db.ChangeTracker.Entries<Transaction>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && x.Entity.PayRegard == PayRegards.ScheduleDeposit
                && (x.Entity.ScheduleId != null || x.Entity.Schedule != null)
                && (x.State != EntityState.Modified || x.Property(t => t.BesPrice).IsModified || x.Property(t => t.BedPrice).IsModified
                    || x.Property(t => t.IsVoided).IsModified || x.Property(t => t.Deleted).IsModified || x.Property(t => t.ScheduleId).IsModified))
            .Select(x => x.Entity).ToList();
        foreach (var deposit in deposits.DistinctBy(x => x.Schedule ?? (object)x.ScheduleId))
        {
            var row = New(FlowEventKind.DepositChanged, schedule: deposit.ScheduleId);
            row.Schedule = deposit.Schedule;
            events.Add(row);
        }
        return events;
    }

    /// <summary>Payments of which a part is being given back, or no longer is.</summary>
    private static List<long> Refunded(StudioDbContext db)
        => db.ChangeTracker.Entries<PaymentAllocation>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && (x.Entity.RefundTransactionId != null || x.Entity.RefundTransaction != null))
            .Select(x => x.Entity.Payment?.Id ?? x.Entity.PaymentId).Where(x => x > 0).Distinct().ToList();

    private static bool IsWritten(EntityEntry<Project> entry) => entry.State is EntityState.Added or EntityState.Modified;

    private void Track(List<FlowEvent> events, EntityEntry<Project> entry, FlowEventKind kind, ProjectWorkKind? work, string property)
    {
        var prop = entry.Property(property);
        var added = entry.State == EntityState.Added;
        var to = prop.CurrentValue as long?;
        var from = added ? null : prop.OriginalValue as long?;
        if (from == to || !added && !prop.IsModified)
            return;
        var row = New(kind, project: entry.Entity.Id);
        (row.Project, row.Work, row.FromId, row.ToId) = (entry.Entity, work, from, to);
        events.Add(row);
    }

    private FlowEvent New(FlowEventKind kind, long? project = null, long? schedule = null) => new()
    {
        Kind = kind, ProjectId = project is > 0 ? project : null, ScheduleId = schedule is > 0 ? schedule : null,
        AtUtc = DateTime.UtcNow, ById = currentUserService.UserId is > 0 and var id ? id : null
    };
}

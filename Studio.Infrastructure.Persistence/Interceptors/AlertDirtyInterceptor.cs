using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Features.Alerts;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Entities.Projects;

namespace Studio.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Hints the alert worker after a save that touched data alerts are computed from (projects and their times, payments, cheques,
/// appointments, follow-ups). It only sends a "tenant is dirty" hint AFTER a successful commit — no evaluation, no business decision, and
/// alert tables themselves never trigger it (no feedback loop).
/// </summary>
public sealed class AlertDirtyInterceptor(IAlertEvaluationSignal signal) : SaveChangesInterceptor
{
    private bool _relevant;

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Collect(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Collect(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Notify(eventData.Context);
        return base.SavedChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Notify(eventData.Context);
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) => _relevant = false;

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _relevant = false;
        return Task.CompletedTask;
    }

    private void Collect(DbContext context)
    {
        if (context is null || _relevant)
            return;
        _relevant = context.ChangeTracker.Entries()
            .Any(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                      && e.Entity is Project or ProjectTime or ProjectPhoto or ProjectVideo or ProjectAlbum or ProjectStaff or ProjectProjectType
                          or ProjectCorrection or Transaction or Cheque or Schedule or Track or TrackDetail or BookingRequest);
    }

    private void Notify(DbContext context)
    {
        if (!_relevant)
            return;
        _relevant = false;
        if (context is StudioDbContext { CurrentTenantId: > 0 } db)
            signal.MarkDirty(db.CurrentTenantId);
    }
}
